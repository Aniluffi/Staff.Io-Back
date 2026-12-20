using StaffIo.Data.Enums;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StaffIo.Data.JsonModels
{
    /// <summary>
    /// Значение истории в формате JSON
    /// </summary>
    public class JsonHistoryValue
    {
        /// <summary>
        /// Значение
        /// </summary>
        public string? Value { get; set; }

        public EnumWorkPlan? WorkPlan { get; set; }

        public bool? AccessCanManage { get; set; }

        public JsonHistoryValue(EnumWorkPlan? workPlan)
        {
            WorkPlan = workPlan;
        }

        public JsonHistoryValue(string? value)
        {
            Value = value;
        }

        public JsonHistoryValue(bool? accessCanManage)
        {
            AccessCanManage = accessCanManage;
        }

        public string GetValueString()
        {
            return JsonSerializer.Serialize(Value);
        }
    }
}
