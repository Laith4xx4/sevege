using AutoMapper;
using WebApplication1.Models;
using WebApplication1.DTOs;

namespace WebApplication1.MappingProfiles
{
    public class SessionMapping : Profile
    {
        public SessionMapping()
        {
            CreateMap<Session, SessionResponseDto>()
                .ForMember(dest => dest.CoachName, opt => opt.MapFrom(src =>
                    (src.Coach != null && src.Coach.User != null && !string.IsNullOrEmpty(src.Coach.User.FirstName))
                    ? $"{src.Coach.User.FirstName} {src.Coach.User.LastName}".Trim()
                    : (src.Coach != null ? src.Coach.User.UserName : "غير محدد")))
                .ForMember(dest => dest.ClassTypeName, opt => opt.MapFrom(src => src.ClassType.Name))
                .ForMember(dest => dest.BookingsCount, opt => opt.MapFrom(src => src.Bookings.Count))
                .ForMember(dest => dest.AttendanceCount, opt => opt.MapFrom(src => src.Attendances.Count))
                .ForMember(dest => dest.Bookings, opt => opt.MapFrom(src => src.Bookings));

            CreateMap<CreateSessionDto, Session>();
            CreateMap<UpdateSessionDto, Session>();
        }
    }
}
