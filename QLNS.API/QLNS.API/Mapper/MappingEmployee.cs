using AutoMapper;
using QLNS.Core.Dto;
using QLNSCore.Entities;

namespace QLNS.API.Mapper
{
    public class MappingEmployee : Profile
    {
        public MappingEmployee()
        {
            CreateMap<Employee, EmployeeDto>()
                .ForMember(d => d.ManagerName, opt => opt.MapFrom(s => s.Manager != null ? s.Manager.FullName : null))
                .ForMember(d => d.WorkShiftName, opt => opt.MapFrom(s => s.WorkShift != null ? s.WorkShift.Name : null))
                .ForMember(d => d.WorkShiftStart, opt => opt.MapFrom(s => s.WorkShift != null ? (TimeSpan?)s.WorkShift.StartTime : null))
                .ForMember(d => d.WorkShiftEnd, opt => opt.MapFrom(s => s.WorkShift != null ? (TimeSpan?)s.WorkShift.EndTime : null));
            CreateMap<EmployeeDto, Employee>();
            CreateMap<Employee, AddEmployeeDto>().ReverseMap();
        }
    }
}
