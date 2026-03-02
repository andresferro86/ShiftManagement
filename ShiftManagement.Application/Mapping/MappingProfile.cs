using AutoMapper;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Employee, EmployeeDto>()
            .ForMember(d => d.CargoNombre, o => o.MapFrom(s => s.Cargo.Nombre));
        CreateMap<CreateEmployeeDto, Employee>();
        CreateMap<UpdateEmployeeDto, Employee>();

        CreateMap<Role, RoleDto>();
        CreateMap<CreateRoleDto, Role>();
        CreateMap<UpdateRoleDto, Role>();

        CreateMap<Shift, ShiftDto>()
            .ConstructUsing(s => new ShiftDto(
                s.Id,
                s.EmployeeId,
                s.Employee != null ? (s.Employee.NombreCompleto ?? "") : "",
                s.StartDateTime,
                s.EndDateTime,
                s.Source,
                s.Status,
                s.ChangeRequestComment
            ));
        CreateMap<CreateShiftDto, Shift>();

        CreateMap<Holiday, HolidayDto>();
        CreateMap<CreateHolidayDto, Holiday>();
    }
}
