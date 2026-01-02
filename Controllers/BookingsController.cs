using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public BookingsController(AppDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetAll()
        {
            var bookings = await _context.Bookings
                .Include(b => b.Member)
                    .ThenInclude(m => m.User)
                .Include(b => b.Session)
                .ToListAsync();

            return _mapper.Map<List<BookingResponseDto>>(bookings);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BookingResponseDto>> Get(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Member)
                    .ThenInclude(m => m.User)
                .Include(b => b.Session)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null) return NotFound();
            return _mapper.Map<BookingResponseDto>(booking);
        }

        [HttpPost]
        public async Task<ActionResult<BookingResponseDto>> Create(CreateBookingDto dto)
        {
            // Check for duplicate booking
            var existingBooking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.SessionId == dto.SessionId && b.MemberId == dto.MemberId);

            if (existingBooking != null)
            {
                if (existingBooking.Status == BookingStatus.Cancelled)
                {
                    // Reactivate the booking
                    existingBooking.Status = BookingStatus.Confirmed;
                    existingBooking.BookingTime = dto.BookingTime;
                    await _context.SaveChangesAsync();
                    return CreatedAtAction(nameof(Get), new { id = existingBooking.Id }, _mapper.Map<BookingResponseDto>(existingBooking));
                }
                return Conflict(new { message = "Member already booked this session." });
            }

            var booking = _mapper.Map<Booking>(dto);
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // Reload to get expanded properties (Member, Session) for the DTO map if needed, 
            // but the DTO map might rely on them being null or we just return basic info. 
            // For safety/consistency with Get, we might want to load them, but usually for Create response 
            // standard practice is to return what we have. 
            // Let's just return the mapped object.

            return CreatedAtAction(nameof(Get), new { id = booking.Id }, _mapper.Map<BookingResponseDto>(booking));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UpdateBookingDto dto)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            _mapper.Map(dto, booking);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // Smart Booking - يستخرج MemberId من Token تلقائيًا
        [HttpPost("book")]
        [Authorize]
        public async Task<ActionResult<BookingResponseDto>> BookSession(BookSessionDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            // Get Member ID from User ID
            var member = await _context.MemberProfiles
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (member == null)
                return BadRequest(new { message = "Member profile not found. Please create a member profile first." });

            // Check if already booked
            var existingBooking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.SessionId == dto.SessionId && b.MemberId == member.Id);

            if (existingBooking != null)
            {
                if (existingBooking.Status == BookingStatus.Cancelled)
                {
                    // Reactivate booking
                    existingBooking.Status = BookingStatus.Confirmed;
                    existingBooking.BookingTime = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    // Reload with includes
                    var reactivated = await _context.Bookings
                        .Include(b => b.Member).ThenInclude(m => m.User)
                        .Include(b => b.Session)
                        .FirstOrDefaultAsync(b => b.Id == existingBooking.Id);

                    return Ok(_mapper.Map<BookingResponseDto>(reactivated));
                }
                return Conflict(new { message = "You have already booked this session." });
            }

            // Create new booking
            var booking = new Booking
            {
                SessionId = dto.SessionId,
                MemberId = member.Id,
                BookingTime = DateTime.UtcNow,
                Status = BookingStatus.Confirmed
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // Reload with includes for proper DTO mapping
            var created = await _context.Bookings
                .Include(b => b.Member).ThenInclude(m => m.User)
                .Include(b => b.Session)
                .FirstOrDefaultAsync(b => b.Id == booking.Id);

            return Ok(_mapper.Map<BookingResponseDto>(created));
        }

        // Get current user's bookings
        [HttpGet("my-bookings")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<BookingResponseDto>>> GetMyBookings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var member = await _context.MemberProfiles
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (member == null)
                return NotFound(new { message = "Member profile not found" });

            var bookings = await _context.Bookings
                .Include(b => b.Member).ThenInclude(m => m.User)
                .Include(b => b.Session).ThenInclude(s => s.ClassType)
                .Include(b => b.Session).ThenInclude(s => s.Coach).ThenInclude(c => c.User)
                .Where(b => b.MemberId == member.Id)
                .OrderByDescending(b => b.BookingTime)
                .ToListAsync();

            return _mapper.Map<List<BookingResponseDto>>(bookings);
        }

        // Cancel a booking
        [HttpPost("cancel/{bookingId}")]
        [Authorize]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var member = await _context.MemberProfiles
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (member == null)
                return NotFound(new { message = "Member profile not found" });

            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null)
                return NotFound();

            // تأكد أن الحجز يخص المستخدم الحالي
            if (booking.MemberId != member.Id)
                return Forbid();

            booking.Status = BookingStatus.Cancelled;

            // Also remove any attendance record for this session/member
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.SessionId == booking.SessionId && a.MemberId == booking.MemberId);

            if (attendance != null)
            {
                _context.Attendances.Remove(attendance);
            }

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
