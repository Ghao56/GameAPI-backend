using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public enum LevelUpStatus
{
    Ok,
    NotFound,
    MaxLevel
}

public sealed class CharacterService(AppDbContext db)
{
    public async Task<CharacterResponse?> CreateAsync(int accountId, CreateCharacterRequest request)
    {
        var characterClass = await db.CharacterClasses.FindAsync(request.ClassId);
        if (characterClass is null)
            return null;

        var (hp, attack, defense) = CalculateStats(characterClass, 1);
        var character = new Character
        {
            Name = request.Name,
            ClassId = characterClass.Id,
            Class = characterClass,
            Level = 1,
            Hp = hp,
            Attack = attack,
            Defense = defense,
            AccountId = accountId
        };
        db.Characters.Add(character);
        await db.SaveChangesAsync();
        return ToResponse(character);
    }

    public async Task<CharacterResponse?> UpdateAsync(int accountId, int characterId, UpdateCharacterRequest request)
    {
        var character = await db.Characters
            .Include(item => item.Class)
            .SingleOrDefaultAsync(item => item.Id == characterId && item.AccountId == accountId);
        if (character is null)
            return null;

        character.Name = request.Name;
        await db.SaveChangesAsync();
        return ToResponse(character);
    }

    public async Task<List<CharacterResponse>> GetMineAsync(int accountId)
    {
        var characters = await db.Characters
            .AsNoTracking()
            .Include(item => item.Class)
            .Where(item => item.AccountId == accountId)
            .OrderBy(item => item.Id)
            .ToListAsync();
        return characters.Select(ToResponse).ToList();
    }

    public async Task<bool> DeleteAsync(int accountId, int characterId)
    {
        var character = await db.Characters.FindAsync(characterId);
        if (character is null || character.AccountId != accountId)
            return false;

        db.Characters.Remove(character);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<(LevelUpStatus Status, CharacterResponse? Character)> LevelUpAsync(int accountId, int characterId)
    {
        var character = await db.Characters
            .Include(item => item.Class)
            .SingleOrDefaultAsync(item => item.Id == characterId && item.AccountId == accountId);
        if (character is null)
            return (LevelUpStatus.NotFound, null);
        if (character.Level >= 100)
            return (LevelUpStatus.MaxLevel, null);

        character.Level++;
        (character.Hp, character.Attack, character.Defense) = CalculateStats(character.Class!, character.Level);
        await db.SaveChangesAsync();
        return (LevelUpStatus.Ok, ToResponse(character));
    }

    private static (int Hp, int Attack, int Defense) CalculateStats(CharacterClass characterClass, int level) =>
        (characterClass.BaseHp + (level - 1) * characterClass.HpPerLevel,
         characterClass.BaseAttack + (level - 1) * characterClass.AttackPerLevel,
         characterClass.BaseDefense + (level - 1) * characterClass.DefensePerLevel);

    private static CharacterResponse ToResponse(Character character) =>
        new(character.Id,
            character.Name,
            character.ClassId,
            character.Class!.Name,
            character.Level,
            character.Hp,
            character.Attack,
            character.Defense,
            character.AccountId);
}
