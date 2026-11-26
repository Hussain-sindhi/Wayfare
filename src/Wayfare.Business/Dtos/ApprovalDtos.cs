using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;


namespace Wayfare.Business.Dtos
{
    public class ApprovalDtos
    {
        public int Id { get; set; }
        public int Sequence { get; set; }
        public ApproverRole Role { get; set; }
        public int ApproverId { get; set; }
        public string? ApproverName { get; set; }
        public int? DelegatedToId { get; set; }
        public ApprovalDecision Decision { get; set; }
        public string? Comments { get; set; }
        public DateTime? DecidedAt { get; set; }
        public DateTime? DueAt { get; set; }
    }


    public class ApprovalStepDto
    {
        public int Id { get; set; }
        public int Sequence { get; set; }
        public ApproverRole Role { get; set; }
        public int ApproverId { get; set; }
        public string? ApproverName { get; set; }
        public int? DelegatedToId { get; set; }
        public ApprovalDecision Decision { get; set; }
        public string? Comments { get; set; }
        public DateTime? DecidedAt { get; set; }
        public DateTime? DueAt { get; set; }
    }

    public class ApprovalDecideDto
    {
        public ApprovalDecision Decision { get; set; }   // Approved or Rejected
        public string? Comments { get; set; }            // required when rejecting
    }

    public class ApprovalDecisionResultDto
    {
        public int StepId { get; set; }
        public ApprovalDecision Decision { get; set; }
        public int TravelRequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public RequestStatus RequestStatus { get; set; }
    }

    public class PendingApprovalDto
    {
        public int StepId { get; set; }
        public int Sequence { get; set; }
        public ApproverRole Role { get; set; }
        public DateTime? DueAt { get; set; }
        public bool ActingAsDelegate { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public TravelRequestDto Request { get; set; } = new();
    }
}
