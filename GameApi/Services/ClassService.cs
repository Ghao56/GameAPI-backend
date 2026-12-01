using GameApi.Data;
using GameApi.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public sealed class ClassService(AppDbContext db)
{
    public async Task<List<ClassResponse>> GetAllAsync() =>
        await db.CharacterClasses
            .AsNoTracking()
            .OrderBy(characterClass => characterClass.Id)
            .Select(characterClass => new ClassResponse(
                characterClass.Id,
                characterClass.Name,
                characterClass.BaseHp,
                characterClass.BaseAttack,
                characterClass.BaseDefense,
                characterClass.HpPerLevel,
                characterClass.AttackPerLevel,
                characterClass.DefensePerLevel))
            .ToListAsync();
}
