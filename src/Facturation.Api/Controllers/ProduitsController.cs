using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Facturation.Api.Models;
using Facturation.Data;
using Facturation.Domain;
using Facturation.Infrastructure.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace Facturation.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    public class ProduitsController : Controller
    {
        private readonly ProduitRepository _repository;
        private readonly IEventPublisher _eventPublisher;

        public ProduitsController(ProduitRepository repository, IEventPublisher eventPublisher)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
        }

        [HttpGet]
        [ResponseCache(CacheProfileName = "Default30")]
        public IActionResult Get()
        {
            IList<Produit> produits = _repository.GetAll();
            IEnumerable<ProduitDto> dtos = produits.Select(DtoMapper.ToDto);
            return Ok(dtos);
        }

        [HttpGet("{reference}")]
        [ResponseCache(CacheProfileName = "Default30")]
        public IActionResult Get(string reference)
        {
            if (string.IsNullOrEmpty(reference))
            {
                return BadRequest("Reference requise.");
            }

            Produit produit = _repository.GetByReference(reference);
            if (produit == null)
            {
                return NotFound();
            }

            return Ok(DtoMapper.ToDto(produit));
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] ProduitDto dto)
        {
            if (dto == null)
            {
                return BadRequest("Produit requis.");
            }

            try
            {
                Produit produit = DtoMapper.ToDomain(dto);
                _repository.Create(produit);
                await PublishEventAsync("ProductCreated", produit);
                ProduitDto created = DtoMapper.ToDto(produit);
                return CreatedAtAction(nameof(Get), new { reference = created.Reference }, created);
            }
            catch (ArgumentNullException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{reference}")]
        public async Task<IActionResult> Put(string reference, [FromBody] ProduitDto dto)
        {
            if (dto == null)
            {
                return BadRequest("Produit requis.");
            }

            if (!string.IsNullOrEmpty(dto.Reference) && !string.Equals(dto.Reference, reference, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("La reference de l'URL ne correspond pas au corps de la requete.");
            }

            dto.Reference = string.IsNullOrEmpty(reference) ? dto.Reference : reference;
            if (string.IsNullOrEmpty(dto.Reference))
            {
                return BadRequest("Reference requise.");
            }

            try
            {
                Produit produit = DtoMapper.ToDomain(dto);
                _repository.Update(produit);
                await PublishEventAsync("ProductUpdated", produit);
                return Ok(DtoMapper.ToDto(produit));
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentNullException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{reference}")]
        public async Task<IActionResult> Delete(string reference)
        {
            if (string.IsNullOrEmpty(reference))
            {
                return BadRequest("Reference requise.");
            }

            _repository.Delete(reference);
            await PublishEventAsync("ProductDeleted", new Produit(reference, string.Empty, 0));
            return NoContent();
        }

        private Task PublishEventAsync(string eventName, Produit produit)
        {
            string payload = JsonConvert.SerializeObject(new
            {
                type = eventName,
                produit.Reference,
                produit.Designation,
                produit.PrixUnitaire
            });

            return _eventPublisher.PublishAsync(eventName, payload);
        }
    }
}
