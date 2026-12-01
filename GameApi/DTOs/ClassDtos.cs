namespace GameApi.DTOs;

public sealed record ClassResponse(
    int Id,
    string Name,
    int BaseHp,
    int BaseAttack,
    int BaseDefense,
    int HpPerLevel,
    int AttackPerLevel,
    int DefensePerLevel);
