using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wayfare.Business.Constants;
using Wayfare.Data;
using Wayfare.Data.Entities;

namespace Wayfare.Api.Seed
{
    // DEVELOPMENT ONLY. Demo data and demo accounts; never run this against production.
    public class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider sp, IConfiguration config)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<IdentityUser>>();

            foreach (var role in Roles.All)
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));

            if (!await db.ExchangeRates.AnyAsync())
            {
                // Demo rates only. Finance maintains the real ones through PUT /api/exchange-rates/{currency}.
                db.ExchangeRates.AddRange(
                    new ExchangeRate { Currency = "USD", RateToBase = 83.50m },
                    new ExchangeRate { Currency = "EUR", RateToBase = 90.00m },
                    new ExchangeRate { Currency = "GBP", RateToBase = 105.00m });
                await db.SaveChangesAsync();
            }

            if (await db.Departments.AnyAsync()) return;  // already seeded

            var password = config["Seed:DemoPassword"]
                ?? throw new InvalidOperationException(
                    "Seed:DemoPassword is missing. Add it to user secrets (see Stage 3, Step 5).");


            // ---- Departments ----
            var eng = new Department { Name = "Engineering", CostCenter = "ENG-100", AnnualTravelBudget = 2_000_000m };
            var fin = new Department { Name = "Finance", CostCenter = "FIN-200", AnnualTravelBudget = 500_000m };
            var ops = new Department { Name = "Operations", CostCenter = "OPS-300", AnnualTravelBudget = 800_000m };
            var exe = new Department { Name = "Executive Office", CostCenter = "EXE-001", AnnualTravelBudget = 1_500_000m };
            db.Departments.AddRange(eng, fin, ops, exe);
            await db.SaveChangesAsync();


            // ---- Employees + Identity users ----
            async Task<Employee> AddPerson(string code, string name, string email, string grade,
                Department dept, string role, Employee? manager)
            {
                var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                var created = await userManager.CreateAsync(user, password);
                if (!created.Succeeded)
                    throw new InvalidOperationException(
                        "Seeding " + email + " failed: " + string.Join("; ", created.Errors.Select(e => e.Description)));
                await userManager.AddToRoleAsync(user, role);

                var employee = new Employee
                {
                    EmployeeCode = code,
                    FullName = name,
                    Email = email,
                    Grade = grade,
                    DepartmentId = dept.Id,
                    ManagerId = manager?.Id,
                    IdentityUserId = user.Id
                };
                db.Employees.Add(employee);
                await db.SaveChangesAsync();
                return employee;
            }

            var executive = await AddPerson("E001", "Elena Executive", "exec@wayfare.local", "G7", exe, Roles.Executive, null);
            var head = await AddPerson("E002", "Hari Head", "depthead@wayfare.local", "G5", eng, Roles.DepartmentHead, executive);
            var manager = await AddPerson("E003", "Maya Manager", "manager@wayfare.local", "G4", eng, Roles.Manager, head);
            await AddPerson("E004", "Evan Employee", "employee@wayfare.local", "G2", eng, Roles.Employee, manager);
            var finance = await AddPerson("E005", "Fiona Finance", "finance@wayfare.local", "G3", fin, Roles.Finance, executive);
            var desk = await AddPerson("E006", "Tara TravelDesk", "traveldesk@wayfare.local", "G3", ops, Roles.TravelDesk, executive);
            await AddPerson("E007", "Adam Admin", "admin@wayfare.local", "G6", ops, Roles.Admin, executive);

            eng.HeadEmployeeId = head.Id;
            fin.HeadEmployeeId = finance.Id;
            ops.HeadEmployeeId = desk.Id;
            exe.HeadEmployeeId = executive.Id;
            await db.SaveChangesAsync();


            // ---- Company-wide policies G1..G7 (INR) ----
            string[] grades = { "G1", "G2", "G3", "G4", "G5", "G6", "G7" };
            decimal[] hotel = { 3000, 4000, 5000, 7000, 9000, 12000, 15000 };
            decimal[] meal = { 1000, 1200, 1500, 2000, 2500, 3000, 4000 };
            decimal[] transport = { 800, 1000, 1200, 1500, 2000, 2500, 3000 };
            FlightClass[] flight =
            {
            FlightClass.Economy, FlightClass.Economy, FlightClass.Economy,
            FlightClass.PremiumEconomy, FlightClass.Business, FlightClass.Business, FlightClass.First
        };
            int[] leadDays = { 14, 14, 10, 7, 7, 3, 0 };
            decimal[] managerOnly = { 25000, 30000, 50000, 75000, 100000, 150000, 250000 };
            decimal[] execAbove = { 100000, 125000, 150000, 200000, 300000, 400000, 600000 };

            for (var i = 0; i < grades.Length; i++)
            {
                db.TravelPolicies.Add(new TravelPolicy
                {
                    DepartmentId = null,
                    Grade = grades[i],
                    MaxHotelPerNight = hotel[i],
                    MaxMealPerDay = meal[i],
                    MaxLocalTransportPerDay = transport[i],
                    AllowedFlightClass = flight[i],
                    AdvanceBookingDays = leadDays[i],
                    ManagerOnlyLimit = managerOnly[i],
                    ExecutiveApprovalAbove = execAbove[i]
                });
            }


            // One department-specific override so the fallback logic can be tested in Stage 5
            db.TravelPolicies.Add(new TravelPolicy
            {
                DepartmentId = eng.Id,
                Grade = "G2",
                MaxHotelPerNight = 4500,
                MaxMealPerDay = 1300,
                MaxLocalTransportPerDay = 1100,
                AllowedFlightClass = FlightClass.Economy,
                AdvanceBookingDays = 7,
                ManagerOnlyLimit = 35000,
                ExecutiveApprovalAbove = 125000
            });

            await db.SaveChangesAsync();
        }
    }
}
