using System;
using GasNCar.Data;

namespace GasNCar.Core
{
    /// <summary>
    /// 汽油类型枚举
    /// </summary>
    public enum FuelType
    {
        Unleaded92,   // 92号汽油
        Unleaded98    // 98号汽油
    }

    /// <summary>
    /// 服务请求结构
    /// 定义车辆需要的服务类型和状态
    /// </summary>
    [Serializable]
    public class ServiceRequest
    {
        public ServiceType serviceType;
        public bool isCompleted;
        public float progress;
        public FuelType requiredFuelType; // 加油需求时需要的汽油类型

        public ServiceRequest(ServiceType type)
        {
            serviceType = type;
            isCompleted = false;
            progress = 0f;
            requiredFuelType = FuelType.Unleaded92; // 默认92号
        }

        public ServiceRequest(ServiceType type, FuelType fuelType)
        {
            serviceType = type;
            isCompleted = false;
            progress = 0f;
            requiredFuelType = fuelType;
        }
    }
}
