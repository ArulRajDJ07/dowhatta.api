using System.Linq.Expressions;
using System.Text.Json;
using AutoMapper;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners;
using DoWhatta.API.Product.Apps.Konnet.Features.FieldPartners.Mapper;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.API.Product.Tests
{
    public class FieldPartnerPatchTests
    {
        private sealed class Repo(List<FieldPartner> rows) : IFieldPartnerRepository
        {
            public Task<FieldPartner> FindByIdAsync(long id, CancellationToken c = default) => Task.FromResult(rows.First(r => r.Id == id));
            public Task<IEnumerable<FieldPartner>> FindAllAsync(Expression<Func<FieldPartner, bool>> e, CancellationToken c = default) => Task.FromResult(rows.Where(e.Compile()));
            public Task<IEnumerable<FieldPartner>> FindAllAsync(CancellationToken c = default) => Task.FromResult<IEnumerable<FieldPartner>>(rows);
            public Task<FieldPartner> FindorAddSync(Expression<Func<FieldPartner, bool>> e, FieldPartner p, CancellationToken c = default) => throw new NotSupportedException();
            public Task<FieldPartner> AddAsync(FieldPartner p, CancellationToken c = default) { p.Id = rows.Count + 1; rows.Add(p); return Task.FromResult(p); }
            public Task<FieldPartner> UpdateAsync(FieldPartner p, CancellationToken c = default) => Task.FromResult(p);
            public Task DeleteAsync(FieldPartner p, CancellationToken c = default) => Task.CompletedTask;
        }

        private static FieldPartnerProfileService Service(List<FieldPartner> rows) =>
            new(new Repo(rows), new MapperConfiguration(c => c.AddProfile<FieldPartnerMapper>(), NullLoggerFactory.Instance).CreateMapper());

        [Fact]
        public async Task Own_save_ignores_nulls_and_keeps_stored_values()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011", DrivingLicense = "keepme", ProfilePhoto = "old" } };
            var body = JsonDocument.Parse("{\"PanCard\":\"abc\",\"ProfilePhoto\":\"def\",\"DrivingLicense\":null}").RootElement;

            await Service(rows).PatchMine("9990000011", body);

            Assert.Equal("keepme", rows[0].DrivingLicense);
            Assert.Equal("abc", rows[0].PanCard);
            Assert.Equal("def", rows[0].ProfilePhoto);
        }

        [Fact]
        public async Task Own_save_cannot_empty_a_required_field_with_text_and_cannot_change_the_mobile()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011", ProfilePhoto = "old" } };
            await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
                Service(rows).PatchMine("9990000011", JsonDocument.Parse("{\"ProfilePhoto\":\"\"}").RootElement));
            await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
                Service(rows).PatchMine("9990000011", JsonDocument.Parse("{\"MobileNumber\":\"1\"}").RootElement));
        }

        private static JsonElement Body(string json) => JsonDocument.Parse(json).RootElement;

        [Fact]
        public async Task Documents_step_needs_the_driving_license_for_a_bike_only()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011", VehicleType = "Bike" } };
            var ex = await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
                Service(rows).PatchMine("9990000011", Body("{\"PanCard\":\"p\",\"ProfilePhoto\":\"f\",\"DrivingLicense\":null}")));
            Assert.Contains("Driving license is required for a Bike", ex.Message);

            await Service(rows).PatchMine("9990000011", Body("{\"PanCard\":\"p\",\"ProfilePhoto\":\"f\",\"DrivingLicense\":\"dl\"}"));
            Assert.Equal("dl", rows[0].DrivingLicense);

            var other = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000012", VehicleType = "Electric Bike" } };
            var saved = await Service(other).PatchMine("9990000012", Body("{\"PanCard\":\"p\",\"ProfilePhoto\":\"f\"}"));
            Assert.DoesNotContain("DrivingLicense", saved.MissingFields);
        }

        [Fact]
        public async Task Ordinary_profile_saves_and_partners_who_already_sent_documents_are_not_held_up()
        {
            var rows = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000011", VehicleType = "Bike", PanCard = "old", ProfilePhoto = "old" } };
            await Service(rows).PatchMine("9990000011", Body("{\"City\":\"Chennai\"}"));
            await Service(rows).PatchMine("9990000011", Body("{\"ProfilePhoto\":\"new\"}"));
            Assert.Equal("new", rows[0].ProfilePhoto);

            var fresh = new List<FieldPartner> { new() { Id = 1, MobileNumber = "9990000013", VehicleType = "Bike" } };
            await Service(fresh).PatchMine("9990000013", Body("{\"City\":\"Chennai\"}"));   // not a documents save
        }
    }
}
