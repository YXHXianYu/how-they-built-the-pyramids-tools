using System;
using AutoWorkout;

// 运行时热更新策略脚本：修改并保存本文件后，运行中的 AutoWorkout.exe 会在 0.3 秒内
// 自动在内存中重新编译并热切换为新算法，无需重启程序或切换游戏窗口！
public sealed class HotTuningStrategy : ITuningStrategy
{
    public string Version { get { return "v2.4 (白条33-43ms甜区 + 淘金前缘节奏自启)"; } }

    // --- Strength Bar state ---
    private const int BUF_LEN = 12;
    private readonly double[] _barT = new double[BUF_LEN];
    private readonly double[] _barX = new double[BUF_LEN];
    private int _barCount = 0;
    private double _barVel = 0.0;
    private bool _barHasVel = false;
    private double _lastBounceTime = -10.0;
    private double _lastStutterTime = -10.0;

    private double _prevTargetCenter = -1000.0;
    private int _stableTargetFrames = 0;

    private bool _waitingRearm = false;
    private double _lastBarClickTime = -10.0;
    private double _lastBarClickTarget = -1000.0;
    private int _lastBarClickDir = 0;

    // --- Gold Panning state ---
    private readonly double[] _panT = new double[BUF_LEN];
    private readonly double[] _panX = new double[BUF_LEN];
    private int _panCount = 0;
    private double _panVel = 0.0;
    private bool _panHasVel = false;
    private double _panLastStutterTime = -10.0;
    private int _panSideLock = 0; // -1 = locked left(A), +1 = locked right(D), 0 = unlocked
    private double _lastPanClickTime = -10.0;
    private double _panIdleSince = -1.0;
    private double _lastPanKickTime = -10.0;
    private int _panKickToggle = -1; // -1 = A, +1 = D
    private double _panPeakNegVel = 0.0;
    private double _panPeakPosVel = 0.0;

    public void Reset()
    {
        _barCount = 0;
        _barVel = 0.0;
        _barHasVel = false;
        _lastBounceTime = -10.0;
        _lastStutterTime = -10.0;
        _prevTargetCenter = -1000.0;
        _stableTargetFrames = 0;
        _waitingRearm = false;
        _lastBarClickTime = -10.0;
        _lastBarClickTarget = -1000.0;
        _lastBarClickDir = 0;

        _panCount = 0;
        _panVel = 0.0;
        _panHasVel = false;
        _panLastStutterTime = -10.0;
        _panSideLock = 0;
        _lastPanClickTime = -10.0;
        _panIdleSince = -1.0;
        _lastPanKickTime = -10.0;
        _panKickToggle = -1;
        _panPeakNegVel = 0.0;
        _panPeakPosVel = 0.0;
    }

    public BarDecision StepBar(BarFrameInput inp, HotConfig cfg)
    {
        BarDecision dec = new BarDecision();

        if (!inp.BarVisible || !inp.PointerFound || inp.TrackWidth <= 0)
        {
            _barCount = 0;
            _barHasVel = false;
            _barVel = 0.0;
            _stableTargetFrames = 0;
            _waitingRearm = false;
            dec.PredX = -1.0;
            return dec;
        }

        double now = inp.NowSec;
        double ptrX = inp.PointerX;

        // 1. Multi-frame sliding window velocity + Elastic Wall Bounce + Stutter Immunity
        if (_barCount == 0)
        {
            PushSample(_barT, _barX, ref _barCount, now, ptrX);
            _barVel = 0.0;
            _barHasVel = false;
        }
        else
        {
            double lastX = _barX[_barCount - 1];
            double lastT = _barT[_barCount - 1];
            double dx = ptrX - lastX;
            double dt = now - lastT;

            if (Math.Abs(dx) >= 0.35)
            {
                if (dt >= 0.001 && dt <= 0.22)
                {
                    double vInst = dx / dt;
                    if (Math.Abs(vInst) <= inp.TrackWidth * 6.0)
                    {
                        if (_barHasVel && Math.Sign(vInst) != Math.Sign(_barVel))
                        {
                            // Pure elastic wall bounce: keep smooth pre-bounce speed magnitude
                            double preservedMag = (Math.Abs(_barVel) >= inp.TrackWidth * 0.8)
                                ? Math.Abs(_barVel)
                                : Math.Abs(vInst);
                            _barVel = Math.Sign(vInst) * preservedMag;
                            _lastBounceTime = now;
                            _barT[0] = now;
                            _barX[0] = ptrX;
                            _barCount = 1;
                            _barHasVel = true;
                        }
                        else if (_barHasVel && dt > 0.026)
                        {
                            // Game frame stutter / dropped frame (>26ms): reset window WITHOUT
                            // letting the stretched dt poison our true velocity estimate!
                            _lastStutterTime = now;
                            _barT[0] = now;
                            _barX[0] = ptrX;
                            _barCount = 1;
                        }
                        else
                        {
                            PushSample(_barT, _barX, ref _barCount, now, ptrX);
                            bool postDisturbanceSettled = ((now - _lastBounceTime) > 0.045) && ((now - _lastStutterTime) > 0.045);
                            if (_barCount >= 3 && postDisturbanceSettled)
                            {
                                int win = Math.Max(3, Math.Min(cfg.BarVelWindowFrames, _barCount));
                                int oldIdx = _barCount - win;
                                double wDt = _barT[_barCount - 1] - _barT[oldIdx];
                                double wDx = _barX[_barCount - 1] - _barX[oldIdx];
                                if (wDt >= 0.020)
                                {
                                    _barVel = wDx / wDt;
                                    _barHasVel = true;
                                }
                            }
                            else if (!_barHasVel && _barCount >= 2)
                            {
                                double wDt = _barT[_barCount - 1] - _barT[0];
                                double wDx = _barX[_barCount - 1] - _barX[0];
                                if (wDt >= 0.008)
                                {
                                    _barVel = wDx / wDt;
                                    _barHasVel = true;
                                }
                            }
                        }
                    }
                }
                else if (dt > 0.22)
                {
                    _barCount = 0;
                    PushSample(_barT, _barX, ref _barCount, now, ptrX);
                    _barVel = 0.0;
                    _barHasVel = false;
                }
            }
            else if (dt > 0.16)
            {
                _barVel = 0.0;
                _barHasVel = false;
            }
        }

        double lastMovedT = _barT[_barCount - 1];
        double lastMovedX = _barX[_barCount - 1];
        // Cap intra-frame extrapolation at 10.5ms so (33ms + 0..10.5ms) stays strictly inside [33..43.5ms] sweet spot!
        double intraSec = Math.Min(Math.Max(0.0, now - lastMovedT), 0.0105);
        double leadSec = intraSec + (cfg.BarLeadMs / 1000.0);
        double predX = _barHasVel ? (lastMovedX + _barVel * leadSec) : ptrX;

        dec.Velocity = _barVel;
        dec.PredX = predX;

        // 2. Target zone selection + Ghost-zone filter
        bool hasTarget = false;
        double tL = 0, tR = 0, tC = 0;
        if (inp.TargetMode == 0 && inp.WhiteZoneFound)
        {
            hasTarget = true;
            tL = inp.WhiteLeft;
            tR = inp.WhiteRight;
            tC = inp.WhiteCenter;
        }
        else if (inp.GoldZoneFound)
        {
            hasTarget = true;
            tL = inp.GoldLeft;
            tR = inp.GoldRight;
            tC = inp.GoldCenter;
        }

        double targetWidthPct = hasTarget ? ((tR - tL) * 100.0 / inp.TrackWidth) : 0.0;
        double goldWidthPct = inp.GoldZoneFound ? ((inp.GoldRight - inp.GoldLeft) * 100.0 / inp.TrackWidth) : 0.0;

        bool targetValidSize = hasTarget && (targetWidthPct >= cfg.BarMinWhitePct || goldWidthPct >= 5.5);
        if (targetValidSize)
        {
            double jumpPct = Math.Abs(tC - _prevTargetCenter) * 100.0 / inp.TrackWidth;
            if (jumpPct <= 1.8)
            {
                _stableTargetFrames++;
            }
            else
            {
                _stableTargetFrames = 1;
                _prevTargetCenter = tC;
            }
        }
        else
        {
            _stableTargetFrames = 0;
            _prevTargetCenter = -1000.0;
        }

        bool targetReady = targetValidSize && (_stableTargetFrames >= cfg.BarMinStableFrames);

        // 3. Re-arm logic
        if (_waitingRearm)
        {
            double sinceClickMs = (now - _lastBarClickTime) * 1000.0;
            if (sinceClickMs >= cfg.BarCooldownMs)
            {
                bool targetShifted = targetReady && Math.Abs(tC - _lastBarClickTarget) > Math.Max(6.0, (tR - tL) * 0.65);
                bool dirReversed = _barHasVel && _lastBarClickDir != 0 && Math.Sign(_barVel) != _lastBarClickDir;
                bool exitedZone = targetReady && (ptrX < tL - 8.0 || ptrX > tR + 8.0);
                if (targetShifted || dirReversed || exitedZone || sinceClickMs >= cfg.BarCooldownMs * 2.5)
                {
                    _waitingRearm = false;
                }
            }
        }

        dec.WaitingRearm = _waitingRearm;

        // 4. Fire decision with tight overshoot guard
        if (inp.CanFire && !_waitingRearm && targetReady)
        {
            bool shouldFire = false;
            double tHalfW = (tR - tL) * 0.5;
            double maxLandingErr = Math.Max(inp.TrackWidth * 0.0155, tHalfW * 1.15);
            double landingErr = Math.Abs(predX - tC);

            if (_barHasVel && _barVel > 20.0)
            {
                if (lastMovedX < tC && predX >= tC && landingErr <= maxLandingErr)
                {
                    shouldFire = true;
                }
            }
            else if (_barHasVel && _barVel < -20.0)
            {
                if (lastMovedX > tC && predX <= tC && landingErr <= maxLandingErr)
                {
                    shouldFire = true;
                }
            }
            else if (ptrX >= tL && ptrX <= tR)
            {
                shouldFire = true;
            }

            if (shouldFire)
            {
                dec.Fire = true;
                dec.DebugNote = string.Format("st={0};wPct={1:F2};err={2:F2}",
                    _stableTargetFrames, targetWidthPct, (predX - tC) * 100.0 / inp.TrackWidth);
                _lastBarClickTime = now;
                _lastBarClickTarget = tC;
                _lastBarClickDir = _barHasVel ? Math.Sign(_barVel) : 0;
                _waitingRearm = true;
            }
        }

        return dec;
    }

    public PanDecision StepPan(PanFrameInput inp, HotConfig cfg)
    {
        PanDecision dec = new PanDecision();
        double now = inp.NowSec;

        if (!inp.BarVisible || inp.TrackWidth <= 0)
        {
            _panCount = 0;
            _panHasVel = false;
            _panVel = 0.0;
            _panSideLock = 0;
            _panIdleSince = -1.0;
            _panPeakNegVel = 0.0;
            _panPeakPosVel = 0.0;
            dec.PredX = -1.0;
            return dec;
        }

        int minWaterPx = Math.Max(25, (int)(inp.TrackWidth * 0.12));
        bool validWater = inp.WaterFound && inp.WaterPixels >= minWaterPx;

        // 1. Auto-kickstart when idle ("按A或D开始摇动", no water yet)
        if (!validWater)
        {
            _panCount = 0;
            _panHasVel = false;
            _panVel = 0.0;
            _panSideLock = 0;
            _panPeakNegVel = 0.0;
            _panPeakPosVel = 0.0;
            dec.PredX = -1.0;

            if (inp.CanFire)
            {
                if (_panIdleSince < 0.0) _panIdleSince = now;
                if ((now - _panIdleSince) >= 0.35 && (now - _lastPanKickTime) >= 0.85 && (now - _lastPanClickTime) >= 0.55)
                {
                    dec.FireKey = _panKickToggle;
                    dec.DebugNote = "kick_idle";
                    _panKickToggle = -_panKickToggle;
                    _lastPanKickTime = now;
                    _lastPanClickTime = now;
                }
            }
            else
            {
                _panIdleSince = -1.0;
            }
            return dec;
        }

        double wx = inp.WaterX;
        double wL = inp.WaterLeft;
        double wR = inp.WaterRight;
        double invW = 100.0 / inp.TrackWidth;

        // 2. Smooth velocity tracking with stutter immunity (dt > 28ms)
        if (_panCount == 0)
        {
            PushSample(_panT, _panX, ref _panCount, now, wx);
            _panVel = 0.0;
            _panHasVel = false;
        }
        else
        {
            double lastX = _panX[_panCount - 1];
            double lastT = _panT[_panCount - 1];
            double dx = wx - lastX;
            double dt = now - lastT;

            if (Math.Abs(dx) >= 0.35)
            {
                if (dt >= 0.001 && dt <= 0.25)
                {
                    double vInst = dx / dt;
                    if (Math.Abs(vInst) <= inp.TrackWidth * 5.0)
                    {
                        if (_panHasVel && Math.Sign(vInst) != Math.Sign(_panVel))
                        {
                            _panT[0] = lastT;
                            _panX[0] = lastX;
                            _panT[1] = now;
                            _panX[1] = wx;
                            _panCount = 2;
                            _panVel = vInst;
                            _panHasVel = true;
                        }
                        else if (_panHasVel && dt > 0.028)
                        {
                            _panLastStutterTime = now;
                            _panT[0] = now;
                            _panX[0] = wx;
                            _panCount = 1;
                        }
                        else
                        {
                            PushSample(_panT, _panX, ref _panCount, now, wx);
                            if ((now - _panLastStutterTime) > 0.045 || !_panHasVel)
                            {
                                int win = Math.Max(2, Math.Min(cfg.PanVelWindowFrames, _panCount));
                                int oldIdx = _panCount - win;
                                double wDt = _panT[_panCount - 1] - _panT[oldIdx];
                                double wDx = _panX[_panCount - 1] - _panX[oldIdx];
                                if (wDt >= 0.012)
                                {
                                    _panVel = wDx / wDt;
                                    _panHasVel = true;
                                }
                            }
                        }
                    }
                }
                else if (dt > 0.25)
                {
                    _panCount = 0;
                    PushSample(_panT, _panX, ref _panCount, now, wx);
                    _panVel = 0.0;
                    _panHasVel = false;
                }
            }
            else if (dt > 0.18)
            {
                _panVel = 0.0;
                _panHasVel = false;
            }
        }

        double velPctS = _panVel * invW;
        double lastMovedT = _panT[_panCount - 1];

        // Stationary water kickstart (if wave stalled completely)
        if (!_panHasVel || Math.Abs(velPctS) < 8.0)
        {
            if (inp.CanFire)
            {
                if (_panIdleSince < 0.0) _panIdleSince = now;
                if ((now - _panIdleSince) >= 0.55 && (now - _lastPanKickTime) >= 0.90 && (now - _lastPanClickTime) >= 0.55)
                {
                    dec.FireKey = (wx * invW >= 50.0) ? 1 : -1;
                    dec.DebugNote = "kick_stall";
                    _lastPanKickTime = now;
                    _lastPanClickTime = now;
                    return dec;
                }
            }
        }
        else
        {
            _panIdleSince = -1.0;
        }

        if (velPctS < _panPeakNegVel) _panPeakNegVel = velPctS;
        if (velPctS > _panPeakPosVel) _panPeakPosVel = velPctS;

        // Strict A <-> D alternation unlock after crossing center
        double waterCenterPct = wx * invW;
        if (_panSideLock == -1 && (waterCenterPct > 46.0 || (_panHasVel && velPctS > 45.0 && waterCenterPct > 35.0)))
        {
            _panSideLock = 0;
            _panPeakPosVel = Math.Max(0.0, velPctS);
        }
        else if (_panSideLock == 1 && (waterCenterPct < 54.0 || (_panHasVel && velPctS < -45.0 && waterCenterPct < 65.0)))
        {
            _panSideLock = 0;
            _panPeakNegVel = Math.Min(0.0, velPctS);
        }

        // 3. Harmonic leading-edge prediction (water oval is ~21% wide; its LEADING edge hits the gold box!)
        // Near the edge the wave decelerates sinusoidally, so effective average velocity over leadSec is ~0.68x
        double intraSec = Math.Min(Math.Max(0.0, now - lastMovedT), 0.0105);
        double leadSec = intraSec + (cfg.PanLeadMs / 1000.0);
        double effDisp = _panHasVel ? (_panVel * 0.68 * leadSec) : 0.0;

        double predLeft = wL + effDisp;
        double predRight = wR + effDisp;
        double predDisplay = (_panHasVel && _panVel < 0) ? predLeft : ((_panHasVel && _panVel > 0) ? predRight : wx);

        dec.Velocity = _panVel;
        dec.PredX = predDisplay;
        dec.SideLock = _panSideLock;

        if (inp.CanFire && _panHasVel && ((now - _lastPanClickTime) * 1000.0 >= cfg.PanCooldownMs))
        {
            double edgePct = cfg.PanEdgePct;
            double leftTrigX = inp.TrackWidth * (edgePct / 100.0);
            double rightTrigX = inp.TrackWidth * (1.0 - edgePct / 100.0);

            double wLPct = wL * invW;
            double wRPct = wR * invW;

            if (_panSideLock != -1 && velPctS < -10.0 && wLPct <= 28.0)
            {
                bool hitByLead = (predLeft <= leftTrigX);
                bool hitByPeak = (_panPeakNegVel <= -75.0 && Math.Abs(velPctS) <= 85.0 && wLPct <= edgePct + 4.5);
                if (hitByLead || hitByPeak)
                {
                    dec.FireKey = -1; // A
                    dec.DebugNote = hitByLead ? "left_lead" : "left_peak";
                    _panSideLock = -1;
                    _panPeakNegVel = 0.0;
                    _lastPanClickTime = now;
                }
            }
            else if (_panSideLock != 1 && velPctS > 10.0 && wRPct >= 72.0)
            {
                bool hitByLead = (predRight >= rightTrigX);
                bool hitByPeak = (_panPeakPosVel >= 75.0 && Math.Abs(velPctS) <= 85.0 && wRPct >= (100.0 - edgePct - 4.5));
                if (hitByLead || hitByPeak)
                {
                    dec.FireKey = 1; // D
                    dec.DebugNote = hitByLead ? "right_lead" : "right_peak";
                    _panSideLock = 1;
                    _panPeakPosVel = 0.0;
                    _lastPanClickTime = now;
                }
            }
        }

        return dec;
    }

    private static void PushSample(double[] ts, double[] xs, ref int count, double t, double x)
    {
        if (count < BUF_LEN)
        {
            ts[count] = t;
            xs[count] = x;
            count++;
        }
        else
        {
            for (int i = 1; i < BUF_LEN; i++)
            {
                ts[i - 1] = ts[i];
                xs[i - 1] = xs[i];
            }
            ts[BUF_LEN - 1] = t;
            xs[BUF_LEN - 1] = x;
        }
    }
}
