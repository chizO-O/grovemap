using System.Collections.Generic;
using iMPrints.Domain.Dtos;

namespace iMPrints.WinForms.Models
{
    public class SubscriptionManagementModel
    {
        public List<SubscriptionDto> Rows { get; set; } = new List<SubscriptionDto>();
        public string SearchText { get; set; } = string.Empty;
        public SubscriptionDto Selected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
