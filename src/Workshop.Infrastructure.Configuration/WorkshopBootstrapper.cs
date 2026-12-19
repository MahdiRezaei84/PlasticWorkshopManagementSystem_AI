using _0_Framework.Application;
using _01_WorkshopQuery.Contracts.Home;
using _01_WorkshopQuery.Contracts.Person;
using _01_WorkshopQuery.Contracts.Worker;
using _01_WorkshopQuery.Query;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Workshop.Application;
using Workshop.Application.Contracts.Account;
using Workshop.Application.Contracts.ActivityType;
using Workshop.Application.Contracts.AdvanceType;
using Workshop.Application.Contracts.Expense;
using Workshop.Application.Contracts.ExpenseType;
using Workshop.Application.Contracts.IncomingLoad;
using Workshop.Application.Contracts.OutgoingLoad;
using Workshop.Application.Contracts.Payment;
using Workshop.Application.Contracts.Person;
using Workshop.Application.Contracts.ProductType;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Application.Contracts.WorkerAdvance;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.AdvanceTypeAgg;
using Workshop.Domain.ExpenseAgg;
using Workshop.Domain.ExpenseTypeAgg;
using Workshop.Domain.IncomingLoadAgg;
using Workshop.Domain.OutgoingLoadAgg;
using Workshop.Domain.PaymentAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;
using Workshop.Domain.UserAgg;
using Workshop.Domain.WorkerActivityAgg;
using Workshop.Domain.WorkerAdvanceAgg;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Identity;
using Workshop.Infrastructure.Repository;

namespace Workshop.Infrastructure.Configuration
{
    public class WorkshopBootstrapper
    {
        public static void Configure(IServiceCollection services, string connectionString)
        {
            #region currentUser
            services.AddHttpContextAccessor();
            services.AddTransient<ICurrentUserService, CurrentUserService>();
            #endregion

            services.AddDbContext<WorkshopContext>(x => x.UseSqlServer(connectionString), ServiceLifetime.Transient);

            #region identity
            // Passwords: at least 8 characters, nothing else forced (PRD §12); Identity stores only the hash.
            services.AddIdentity<ApplicationUser, IdentityRole<long>>(options =>
                {
                    options.Password.RequiredLength = AccountValidator.MinimumPasswordLength;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.User.RequireUniqueEmail = false;
                })
                .AddEntityFrameworkStores<WorkshopContext>();
            #endregion

            #region account
            services.AddTransient<IUserRepository, UserRepository>();
            services.AddTransient<IAccountApplication, AccountApplication>();
            #endregion

            #region activityType
            services.AddTransient<IActivityTypeRepository, ActivityTypeRepository>();
            services.AddTransient<IActivityTypeApplication, ActivityTypeApplication>();
            #endregion

            #region productType
            services.AddTransient<IProductTypeRepository, ProductTypeRepository>();
            services.AddTransient<IProductTypeApplication, ProductTypeApplication>();
            #endregion

            #region advanceType
            services.AddTransient<IAdvanceTypeRepository, AdvanceTypeRepository>();
            services.AddTransient<IAdvanceTypeApplication, AdvanceTypeApplication>();
            #endregion

            #region expenseType
            services.AddTransient<IExpenseTypeRepository, ExpenseTypeRepository>();
            services.AddTransient<IExpenseTypeApplication, ExpenseTypeApplication>();
            #endregion

            #region person
            services.AddTransient<IPersonRepository, PersonRepository>();
            services.AddTransient<IPersonApplication, PersonApplication>();
            #endregion

            #region workerActivity
            services.AddTransient<IWorkerActivityRepository, WorkerActivityRepository>();
            services.AddTransient<IWorkerActivityApplication, WorkerActivityApplication>();
            #endregion

            #region workerAdvance
            services.AddTransient<IWorkerAdvanceRepository, WorkerAdvanceRepository>();
            services.AddTransient<IWorkerAdvanceApplication, WorkerAdvanceApplication>();
            #endregion

            #region incomingLoad
            services.AddTransient<IIncomingLoadRepository, IncomingLoadRepository>();
            services.AddTransient<IIncomingLoadApplication, IncomingLoadApplication>();
            #endregion

            #region outgoingLoad
            services.AddTransient<IOutgoingLoadRepository, OutgoingLoadRepository>();
            services.AddTransient<IOutgoingLoadApplication, OutgoingLoadApplication>();
            #endregion

            #region payment
            services.AddTransient<IPaymentRepository, PaymentRepository>();
            services.AddTransient<IPaymentApplication, PaymentApplication>();
            #endregion

            #region expense
            services.AddTransient<IExpenseRepository, ExpenseRepository>();
            services.AddTransient<IExpenseApplication, ExpenseApplication>();
            #endregion

            #region workerQuery
            services.AddTransient<IWorkerQuery, WorkerQuery>();
            #endregion

            #region personQuery
            services.AddTransient<IPersonQuery, PersonQuery>();
            #endregion

            #region homeQuery
            services.AddTransient<IHomeQuery, HomeQuery>();
            #endregion
        }
    }
}
