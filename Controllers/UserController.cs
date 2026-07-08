using ApiEcommerce.Models.Dtos;
using ApiEcommerce.Repository.IRepository;
using Asp.Versioning;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiEcommerce.Controllers
{
  [Authorize(Roles = "Admin")]
  [Route("api/v{version:apiVersion}/[controller]")]
  [ApiController]
  [ApiVersionNeutral]
  public class UserController : ControllerBase
  {
    private readonly IUserRepository _userRepository;

    public UserController(IUserRepository userRepository)
    {
      _userRepository = userRepository;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetUsers()
    {
      var users = _userRepository.GetUsers();
      var usersDto = users.Adapt<List<UserDto>>();
      return Ok(usersDto);
    }

    [HttpGet("{userId}", Name = "GetUser")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetUser(string userId)
    {
      var user = _userRepository.GetUser(userId);
      if (user == null)
        return NotFound($"El usuario con id {userId} no existe");

      var userDto = user.Adapt<UserDto>();
      return Ok(userDto);
    }

    [HttpPost(Name = "RegisterUser")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> RegisterUser([FromBody] CreateUserDto createUserDto)
    {
      if (createUserDto == null || !ModelState.IsValid)
        return BadRequest(ModelState);

      if (string.IsNullOrWhiteSpace(createUserDto.Username))
        return BadRequest("Userma,e es requerido");

      if (!_userRepository.IsUniqueUser(createUserDto.Username))
        return BadRequest("El usuario ya existe");

      var result = await _userRepository.Register(createUserDto);
      if (result == null)
        return StatusCode(500, "Error al registrar el usuario");

      return CreatedAtRoute("GetUser", new { userId = result.Id }, result);
    }

    [HttpPost("Login", Name = "LoginUser")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> LoginUser([FromBody] UserLoginDto userLoginDto)
    {
      if (userLoginDto == null || !ModelState.IsValid)
        return BadRequest(ModelState);

      var user = await _userRepository.Login(userLoginDto);
      if (user == null)
        return Unauthorized();

      return Ok(user);
    }
  }
}
