using Medicines.Application.Interfaces;
using Medicines.Application.Services;
using Medicines.Domain.Entities;
using Medicines.Domain.Exceptions;// Necesario para DomainException
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Medicines.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MedicinesController : ControllerBase
    {
        private readonly IMedicineService _medicineService; // Renombrado de _providerService

        public MedicinesController(IMedicineService medicineService)
        {
            _medicineService = medicineService;
        }

        private static int ParseActorId(string? header)
        {
            return int.TryParse(header, out var id) ? id : 0;
        }

        [HttpPost]
        [ProducesResponseType(typeof(Medicine), (int)HttpStatusCode.Created)]
        [ProducesResponseType((int)HttpStatusCode.BadRequest)]
        public async Task<IActionResult> Register(
            [FromBody] Medicine medicine, // Renombrado de provider
            [FromHeader(Name = "X-Actor-Id")] string? actorHeader)
        {
            try
            {
                var actorId = ParseActorId(actorHeader);

                // medicine.LinkedLots ya viene lleno desde el JSON del front
                var createdMedicine = await _medicineService.RegisterAsync(medicine, actorId);

                return CreatedAtAction(nameof(GetById), new { id = createdMedicine.id }, createdMedicine);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    errors = ex.Errors
                });
            }
            catch (DomainException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        [ProducesResponseType((int)HttpStatusCode.BadRequest)]
        [ProducesResponseType((int)HttpStatusCode.NotFound)]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] Medicine medicine,
            [FromHeader(Name = "X-Actor-Id")] string? actorHeader)
        {
            try
            {
                var actorId = ParseActorId(actorHeader);
                medicine.id = id;
                await _medicineService.UpdateAsync(medicine, actorId);
                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    errors = ex.Errors
                });
            }
            catch (DomainException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<Medicine>), (int)HttpStatusCode.OK)]
        public async Task<IActionResult> GetAll()
        {
            var medicines = await _medicineService.ListAsync();
            return Ok(medicines);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Medicine), (int)HttpStatusCode.OK)]
        [ProducesResponseType((int)HttpStatusCode.NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var medicine = await _medicineService.GetByIdAsync(id);
            if (medicine == null)
            {
                return NotFound(new { error = $"Medicamento con ID {id} no encontrado." });
            }

            return Ok(medicine);
        }

        [HttpDelete("{id}")]
        [ProducesResponseType((int)HttpStatusCode.NoContent)]
        [ProducesResponseType((int)HttpStatusCode.NotFound)]
        public async Task<IActionResult> Delete(
            int id,
            [FromHeader(Name = "X-Actor-Id")] string? actorHeader)
        {
            try
            {
                var actorId = ParseActorId(actorHeader);
                await _medicineService.SoftDeleteAsync(id, actorId);
                return NoContent();
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
        }
    }
}