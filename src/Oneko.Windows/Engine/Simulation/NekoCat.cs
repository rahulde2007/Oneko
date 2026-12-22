namespace Oneko.Windows.Engine.Simulation;

/// <summary>
/// Core Oneko movement and idle state machine, ported 1:1 from oneko.js and reference NekoCat.
/// Operates in virtual desktop DIP/logical coordinates (top-left origin, Y down).
/// </summary>
public sealed class NekoCat
{
    public const double TickIntervalSeconds = 0.1; // 100ms tick matching oneko.js
    public const double BaseSpeed = 10.0;          // 10px per 100ms tick from oneko.js
    public const double IdleDistanceThreshold = 48.0;

    private readonly Func<int, int> _randomNext;
    private int _frameCount;
    private int _idleTime;
    private CatAnimation? _idleAnimation;
    private int _idleAnimFrame;
    private double _logicAccum;

    public double PosX { get; private set; }
    public double PosY { get; private set; }
    public CatAnimation CurrentAnimation { get; private set; } = CatAnimation.Idle;
    public int CurrentSpriteFrame { get; private set; }

    public double BoundsLeft { get; private set; }
    public double BoundsTop { get; private set; }
    public double BoundsWidth { get; private set; } = 1920;
    public double BoundsHeight { get; private set; } = 1080;

    public double SpeedMultiplier { get; set; } = 1.0;
    public bool IsPaused { get; set; }
    public bool AnimationEnabled { get; set; } = true;

    public double EffectiveSpeed => BaseSpeed * Math.Clamp(SpeedMultiplier, 0.2, 4.0);

    public event Action<double>? Stepped;
    public event Action? Napped;
    public event Action? Scratched;

    public NekoCat(double startX = 100, double startY = 100, Func<int, int>? randomNext = null)
    {
        PosX = double.IsFinite(startX) ? startX : 100;
        PosY = double.IsFinite(startY) ? startY : 100;
        _randomNext = randomNext ?? (max => Random.Shared.Next(max));
    }

    public void SetBounds(double left, double top, double width, double height)
    {
        BoundsLeft = double.IsFinite(left) ? left : 0;
        BoundsTop = double.IsFinite(top) ? top : 0;
        BoundsWidth = double.IsFinite(width) ? Math.Max(64, width) : 1920;
        BoundsHeight = double.IsFinite(height) ? Math.Max(64, height) : 1080;
        ClampToBounds();
    }

    public void SetPosition(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) return;
        PosX = x;
        PosY = y;
        ClampToBounds();
    }

    /// <summary>
    /// Advances the simulation by dt seconds, running 100ms logic ticks.
    /// Returns true if a logic tick occurred.
    /// </summary>
    public bool Update(double dtSeconds, double mouseX, double mouseY)
    {
        if (IsPaused || !double.IsFinite(dtSeconds) || dtSeconds <= 0)
        {
            return false;
        }
        if (!double.IsFinite(mouseX) || !double.IsFinite(mouseY))
        {
            return false;
        }

        _logicAccum += dtSeconds;
        bool ticked = false;

        // Cap catch-up ticks to avoid spiral after system sleep/resume.
        if (_logicAccum > TickIntervalSeconds * 5)
        {
            _logicAccum = TickIntervalSeconds;
        }

        while (_logicAccum >= TickIntervalSeconds)
        {
            _logicAccum -= TickIntervalSeconds;
            LogicTick(mouseX, mouseY);
            ticked = true;
        }

        return ticked;
    }

    /// <summary>
    /// Executes a single 100ms Oneko logic tick.
    /// </summary>
    public void LogicTick(double mouseX, double mouseY)
    {
        if (IsPaused || !double.IsFinite(mouseX) || !double.IsFinite(mouseY))
        {
            return;
        }

        _frameCount++;

        double diffX = PosX - mouseX;
        double diffY = PosY - mouseY;
        double distance = Math.Sqrt(diffX * diffX + diffY * diffY);
        double speed = EffectiveSpeed;

        if (distance < speed || distance < IdleDistanceThreshold)
        {
            IdleLogic();
            return;
        }

        _idleAnimation = null;
        _idleAnimFrame = 0;

        if (_idleTime > 1)
        {
            CurrentAnimation = CatAnimation.Alert;
            CurrentSpriteFrame = 0;
            _idleTime = Math.Min(_idleTime, 7) - 1;
            return;
        }

        string dir = string.Empty;
        if (diffY / distance > 0.5) dir += "N";
        if (diffY / distance < -0.5) dir += "S";
        if (diffX / distance > 0.5) dir += "W";
        if (diffX / distance < -0.5) dir += "E";

        CurrentAnimation = Enum.TryParse<CatAnimation>(dir, out var parsed) ? parsed : CatAnimation.Idle;
        CurrentSpriteFrame = AnimationEnabled ? _frameCount : 0;

        PosX -= (diffX / distance) * speed;
        PosY -= (diffY / distance) * speed;
        ClampToBounds();

        Stepped?.Invoke(speed);
    }

    private void IdleLogic()
    {
        _idleTime++;

        if (_idleTime > 10 && _idleAnimation is null && _randomNext(200) == 0)
        {
            var pool = new List<CatAnimation> { CatAnimation.Sleeping, CatAnimation.ScratchSelf };
            if (PosX < BoundsLeft + 32) pool.Add(CatAnimation.ScratchWallW);
            if (PosY < BoundsTop + 32) pool.Add(CatAnimation.ScratchWallN);
            if (PosX > BoundsLeft + BoundsWidth - 32) pool.Add(CatAnimation.ScratchWallE);
            if (PosY > BoundsTop + BoundsHeight - 32) pool.Add(CatAnimation.ScratchWallS);

            _idleAnimation = pool[_randomNext(pool.Count)];
            if (_idleAnimation == CatAnimation.Sleeping)
            {
                Napped?.Invoke();
            }
            else
            {
                Scratched?.Invoke();
            }
        }

        switch (_idleAnimation)
        {
            case CatAnimation.Sleeping:
                if (_idleAnimFrame < 8)
                {
                    CurrentAnimation = CatAnimation.Tired;
                    CurrentSpriteFrame = 0;
                }
                else
                {
                    CurrentAnimation = CatAnimation.Sleeping;
                    CurrentSpriteFrame = AnimationEnabled ? _idleAnimFrame / 4 : 0;
                }

                if (_idleAnimFrame > 192)
                {
                    ResetIdle();
                }
                break;

            case CatAnimation.ScratchSelf:
            case CatAnimation.ScratchWallN:
            case CatAnimation.ScratchWallS:
            case CatAnimation.ScratchWallE:
            case CatAnimation.ScratchWallW:
                CurrentAnimation = _idleAnimation.Value;
                CurrentSpriteFrame = AnimationEnabled ? _idleAnimFrame : 0;
                if (_idleAnimFrame > 9)
                {
                    ResetIdle();
                }
                break;

            default:
                CurrentAnimation = CatAnimation.Idle;
                CurrentSpriteFrame = 0;
                return;
        }

        _idleAnimFrame++;
    }

    private void ResetIdle()
    {
        _idleAnimation = null;
        _idleAnimFrame = 0;
    }

    private void ClampToBounds()
    {
        double minX = BoundsLeft + 16;
        double maxX = BoundsLeft + BoundsWidth - 16;
        double minY = BoundsTop + 16;
        double maxY = BoundsTop + BoundsHeight - 16;

        PosX = Math.Clamp(PosX, minX, Math.Max(minX, maxX));
        PosY = Math.Clamp(PosY, minY, Math.Max(minY, maxY));
    }
}
