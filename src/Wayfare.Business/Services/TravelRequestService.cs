using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class TravelRequestService(
    ITravelRequestRepository repo,
    IValidator<TravelRequestSaveDto> createValidator,
    IValidator<TravelRequestUpdateDto> updateValidator,
    IValidator<ItinerarySegmentSaveDto> segmentValidator) : ITravelRequestService
    {
        public async Task<TravelRequestDto> CreateAsync(int employeeId, TravelRequestSaveDto dto, CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(dto, ct);

            var sequence = await repo.NextRequestSequenceAsync(ct);
            var request = new TravelRequest
            {
                RequestNumber = $"{NumberPrefixes.TravelRequest}-{DateTime.UtcNow.Year}-{sequence:D6}",
                EmployeeId = employeeId,
                Status = RequestStatus.Draft,
                EstimatedCost = 0m
            };
            Apply(request, dto);

            await repo.AddAsync(request, ct);
            await repo.SaveChangesAsync(ct);
            return request.ToDto();
        }


        public async Task<TravelRequestDto> GetAsync(int employeeId, int id, CancellationToken ct = default)
        {
            var request = await LoadOwnedAsync(employeeId, id, ct);
            return request.ToDto();
        }

        public async Task<TravelRequestDto> UpdateAsync(int employeeId, int id, TravelRequestUpdateDto dto, CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(dto, ct);
            var request = await LoadEditableAsync(employeeId, id, ct);

            byte[] rowVersion;
            try { rowVersion = Convert.FromBase64String(dto.RowVersion); }
            catch (FormatException) { throw new BusinessRuleException("RowVersion is not valid. Reload the request and try again."); }

            var outside = request.Segments.Any(s =>
                s.DepartureAt.Date < dto.StartDate.Date || s.DepartureAt.Date > dto.EndDate.Date);
            if (outside)
                throw new BusinessRuleException(
                    "Some itinerary segments depart outside the new travel dates. Remove or re-add them first.");

            repo.SetOriginalRowVersion(request, rowVersion);
            Apply(request, dto);

            await repo.SaveChangesAsync(ct);
            return request.ToDto();
        }


        public async Task<TravelRequestDto> AddSegmentAsync(int employeeId, int id, ItinerarySegmentSaveDto dto, CancellationToken ct = default)
        {
            await segmentValidator.ValidateAndThrowAsync(dto, ct);
            var request = await LoadEditableAsync(employeeId, id, ct);

            if (request.Segments.Count >= Limits.MaxSegmentsPerRequest)
                throw new BusinessRuleException($"A request can have at most {Limits.MaxSegmentsPerRequest} itinerary segments.");

            if (dto.DepartureAt.Date < request.StartDate.Date || dto.DepartureAt.Date > request.EndDate.Date)
                throw new BusinessRuleException("The segment must depart between the trip start date and end date.");

            request.Segments.Add(new ItinerarySegment
            {
                Mode = dto.Mode,
                Origin = dto.Origin.Trim(),
                Destination = dto.Destination.Trim(),
                DepartureAt = dto.DepartureAt,
                ArrivalAt = dto.ArrivalAt,
                TravelClass = dto.Mode == TravelMode.Flight ? dto.TravelClass : null, 
                EstimatedCost = dto.EstimatedCost
            });
            request.EstimatedCost = request.Segments.Sum(s => s.EstimatedCost);

            await repo.SaveChangesAsync(ct);
            return request.ToDto();
        }


        public async Task<TravelRequestDto> RemoveSegmentAsync(int employeeId, int id, int segmentId, CancellationToken ct = default)
        {
            var request = await LoadEditableAsync(employeeId, id, ct);

            var segment = request.Segments.FirstOrDefault(s => s.Id == segmentId)
                ?? throw new NotFoundException($"Segment {segmentId} was not found on request {id}.");

            request.Segments.Remove(segment);   // orphan => deleted on save (required relationship, cascade)
            request.EstimatedCost = request.Segments.Sum(s => s.EstimatedCost);

            await repo.SaveChangesAsync(ct);
            return request.ToDto();
        }


        public async Task<PagedResult<TravelRequestDto>> GetMineAsync(int employeeId, TravelRequestQuery query, CancellationToken ct = default)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxPageSize);

            var (items, total) = await repo.GetMineAsync(employeeId, query.Status, page, pageSize, ct);

            return new PagedResult<TravelRequestDto>
            {
                Items = items.Select(r => r.ToDto()).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<TravelRequestDto> GetForViewerAsync(int viewerId, bool canViewAll, int id, CancellationToken ct = default)
        {
            var request = await repo.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Travel request {id} was not found.");

            if (!CanView(request, viewerId, canViewAll))
                throw new ForbiddenException("You do not have access to this travel request.");

            return request.ToDto();
        }

        public async Task<PagedResult<TravelRequestDto>> GetTeamAsync(int viewerId, TravelRequestQuery query, CancellationToken ct = default)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxPageSize);

            var (items, total) = await repo.GetTeamAsync(viewerId, query.Status, page, pageSize, ct);

            return new PagedResult<TravelRequestDto>
            {
                Items = items.Select(r => r.ToDto()).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        private static bool CanView(TravelRequest request, int viewerId, bool canViewAll)
        {
            if (request.EmployeeId == viewerId) return true;
            if (request.Status == RequestStatus.Draft) return false;   // drafts are private
            if (canViewAll) return true;
            if (request.ApprovalSteps.Any(s => s.ApproverId == viewerId || s.DelegatedToId == viewerId)) return true;

            return request.Employee?.ManagerId == viewerId
                || request.Employee?.Department?.HeadEmployeeId == viewerId;
        }


        // ---------- helpers ----------

        private async Task<TravelRequest> LoadOwnedAsync(int employeeId, int id, CancellationToken ct)
        {
            var request = await repo.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Travel request {id} was not found.");

            if (request.EmployeeId != employeeId)
                throw new ForbiddenException("You can only access your own travel requests.");

            return request;
        }

        private async Task<TravelRequest> LoadEditableAsync(int employeeId, int id, CancellationToken ct)
        {
            var request = await LoadOwnedAsync(employeeId, id, ct);

            if (request.Status != RequestStatus.Draft)
                throw new BusinessRuleException($"Only Draft requests can be changed. This request is {request.Status}.");

            return request;
        }


        private static void Apply(TravelRequest request, TravelRequestSaveDto dto)
        {
            request.Purpose = dto.Purpose.Trim();
            request.FromCity = dto.FromCity.Trim();
            request.ToCity = dto.ToCity.Trim();
            request.StartDate = dto.StartDate.Date;
            request.EndDate = dto.EndDate.Date;
            request.Currency = dto.Currency;
            request.AdvanceRequested = dto.AdvanceRequested;
        }
    }
}
