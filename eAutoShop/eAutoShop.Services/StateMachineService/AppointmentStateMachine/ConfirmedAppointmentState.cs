using eAutoShop.Model.Exceptions;
using eAutoShop.Model.Model;
using eAutoShop.Services.Database;
using eAutoShop.Services.Helpers;
using MapsterMapper;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace eAutoShop.Services.StateMachineService.AppointmentStateMachine
{
    public class ConfirmedAppointmentState : BaseAppointmentState
    {
        public ConfirmedAppointmentState(AutoShopContext context, IMapper mapper, IServiceProvider serviceProvider): base(context, mapper, serviceProvider)
        {
        }

        public override async Task<AppointmentModel> Start(Appointment entity, string actorUsername)
        {
            var now = DateTime.UtcNow;

            entity.StartedBy = actorUsername;
            entity.StartedAt = now;
            entity.State = AppointmentStates.Ongoing;

            await _context.SaveChangesAsync();

            return _mapper.Map<AppointmentModel>(entity);
        }

        public override async Task<AppointmentModel> Cancel(Appointment entity, string reason, string actorUsername)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new UserException("Cancellation reason is required.");

            reason = reason.Trim();

            if (reason.Length > 500)
                throw new UserException("Cancellation reason can contain at most 500 characters.");

            var now = DateTime.UtcNow;

            entity.CancellationReason = reason;
            entity.CancelledBy = actorUsername;
            entity.CancelledAt = now;
            entity.State = AppointmentStates.Cancelled;

            await _context.SaveChangesAsync();

            return _mapper.Map<AppointmentModel>(entity);
        }

        public override async Task<List<string>> AllowedActions()
        {
            var list = await base.AllowedActions();

            list.Add("Start");
            list.Add("Cancel");

            return list;
        }
    }
}