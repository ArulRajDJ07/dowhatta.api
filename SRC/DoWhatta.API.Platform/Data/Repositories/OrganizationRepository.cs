using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;
using DoWhatta.API.Repositories.Interface;
using DoWhatta.API.Data;

namespace DoWhatta.API.Repositories;

public class OrganizationRepository(DoWhattaDBContext context)
    : BaseRepository<Organization>(context), IOrganizationRepository
{
}