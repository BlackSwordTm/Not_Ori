using UnityEngine;

/// <summary>
/// База для состояния контроллера. Состояния — это механики перемещения:
/// обычное движение (прыжок/двойной прыжок/парение), скольжение по стене, лазание,
/// рывок, крюк-кошка и отклик (Bash).
/// </summary>
public abstract class PlayerStateBase
{
    protected readonly PlayerController C;
    protected readonly PlayerMotor M;
    protected readonly PlayerMovementConfig Cfg;

    protected PlayerStateBase(PlayerController controller)
    {
        C = controller;
        M = controller.Motor;
        Cfg = controller.Config;
    }

    public abstract PlayerStateId Id { get; }

    public virtual void Enter() { }

    /// <summary>
    /// Выход из состояния. ВАЖНО: не обнуляй здесь скорость — состояния, которые перед
    /// переходом сами задают скорость (прыжок с лазания/стены), её потеряют.
    /// Гасить скорость нужно в Enter того состояния, которому это нужно.
    /// </summary>
    public virtual void Exit() { }

    public abstract void FixedTick(float dt);

    /// <summary>Запрос перехода в другое состояние.</summary>
    protected void To(PlayerStateId id) => C.RequestState(id);
}
