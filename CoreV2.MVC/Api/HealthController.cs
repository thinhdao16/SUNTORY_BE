using Asp.Versioning;
using CoreV2.Application.Features.Health.Queries;
using CoreV2.Domain.Constants;
using CoreV2.Domain.Models.Common;
using CoreV2.Domain.Models.Health;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreV2.MVC.Api
{
    [Authorize]
    [ControllerName("health")]
    public class HealthController : BaseV1Controller
    {
        [AllowAnonymous]
        [HttpGet("blood-types")]
        public async Task<ActionResult> GetAllBloodTypes([FromQuery] GetAllBloodTypesQuery query, CancellationToken cancellationToken)
        {
            var bloodTypes = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<BloodTypeListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = bloodTypes,
            });
        }

        [AllowAnonymous]
        [HttpGet("health-conditions")]
        public async Task<ActionResult> GetAllHealthConditions([FromQuery] GetAllHealthConditionsQuery query, CancellationToken cancellationToken)
        {
            var healthConditions = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<HealthConditionGroupedModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = healthConditions,
            });
        }

        [AllowAnonymous]
        [HttpGet("allergies")]
        public async Task<ActionResult> GetAllAllergies([FromQuery] GetAllAllergiesQuery query, CancellationToken cancellationToken)
        {
            var allergies = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<AllergyGroupedModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = allergies,
            });
        }

        [AllowAnonymous]
        [HttpGet("medications")]
        public async Task<ActionResult> GetAllMedications([FromQuery] GetAllMedicationsQuery query, CancellationToken cancellationToken)
        {
            var medications = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<MedicationGroupedModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medications,
            });
        }

        [AllowAnonymous]
        [HttpGet("lifestyles")]
        public async Task<ActionResult> GetAllLifestyles([FromQuery] GetAllLifestylesQuery query, CancellationToken cancellationToken)
        {
            var lifestyles = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<LifestyleGroupedModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = lifestyles,
            });
        }

        [AllowAnonymous]
        [HttpGet("severities")]
        public async Task<ActionResult> GetAllSeverities([FromQuery] GetAllSeveritiesQuery query, CancellationToken cancellationToken)
        {
            var severities = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<SeverityListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = severities,
            });
        }

        [AllowAnonymous]
        [HttpGet("medication-times")]
        public async Task<ActionResult> GetAllMedicationTimes([FromQuery] GetAllMedicationTimesQuery query, CancellationToken cancellationToken)
        {
            var medicationTimes = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<MedicationTimeListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medicationTimes,
            });
        }

        [AllowAnonymous]
        [HttpGet("medication-frequencies")]
        public async Task<ActionResult> GetAllMedicationFrequencies([FromQuery] GetAllMedicationFrequenciesQuery query, CancellationToken cancellationToken)
        {
            var medicationFrequencies = await Mediator.Send(query, cancellationToken);

            return Ok(new Response<List<MedicationFrequencyListModel>>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = medicationFrequencies,
            });
        }

        [AllowAnonymous]
        [HttpGet("all-data")]
        public async Task<ActionResult> GetAllHealthData(CancellationToken cancellationToken)
        {
            // Gọi các query tuần tự để tránh lỗi DbContext threading
            var bloodTypes = await Mediator.Send(new GetAllBloodTypesQuery(), cancellationToken);
            var healthConditions = await Mediator.Send(new GetAllHealthConditionsQuery(), cancellationToken);
            var allergies = await Mediator.Send(new GetAllAllergiesQuery(), cancellationToken);
            var medications = await Mediator.Send(new GetAllMedicationsQuery(), cancellationToken);
            var lifestyles = await Mediator.Send(new GetAllLifestylesQuery(), cancellationToken);
            var severities = await Mediator.Send(new GetAllSeveritiesQuery(), cancellationToken);
            var medicationTimes = await Mediator.Send(new GetAllMedicationTimesQuery(), cancellationToken);
            var medicationFrequencies = await Mediator.Send(new GetAllMedicationFrequenciesQuery(), cancellationToken);

            // Flatten data for backward compatibility in all-data endpoint
            var flattenedHealthConditions = healthConditions.SelectMany(g => g.HealthConditions).ToList();
            var flattenedAllergies = allergies.SelectMany(g => g.Allergies).ToList();
            var flattenedMedications = medications.SelectMany(g => g.Medications).ToList();
            var flattenedLifestyles = lifestyles.SelectMany(g => g.Lifestyles).ToList();

            // Tạo response tổng hợp
            var healthData = new HealthDataModel
            {
                BloodTypes = bloodTypes,
                GroupedHealthConditions = healthConditions, // New grouped format
                GroupedAllergies = allergies, // New grouped format
                GroupedMedications = medications, // New grouped format
                GroupedLifestyles = lifestyles, // New grouped format
                Severities = severities,
                MedicationTimes = medicationTimes,
                MedicationFrequencies = medicationFrequencies
            };

            return Ok(new Response<HealthDataModel>(AppEnums.ResponseResult.SUCCESS)
            {
                Data = healthData,
            });
        }
    }
}