using Farland.Core;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class BattleScreen
{
    const float AutoTurnDelay = .55f;
    internal const int AutoContinueDelay = 3;
    Button autoToggle,
        continueButton;
    VisualElement countdownBar;
    bool autoStopPending;

    // A stop holds the current encounter. Only an explicit change turns auto off.
    enum AutoMode
    {
        Off,
        Running,
        Paused,
    }

    AutoMode autoMode;
    bool autoEnabled => autoMode == AutoMode.Running;
    bool autoWanted => autoMode != AutoMode.Off;
    bool applicationPaused,
        lostFocus;
    int autoStartFrame,
        countdownNumber;
    float autoRemaining;
    int shownStamina,
        shownRecovery;

    void BindAuto()
    {
        autoMode = AutoMode.Off;
        autoToggle = Button("auto");
        continueButton = Button("continue");
        autoToggle.clicked += () =>
        {
            if (!inTown && duel != null && skillMenu == null && !intro.Showing)
                SetAuto(autoWanted ? AutoMode.Off : AutoMode.Running);
        };
        var mark = new VisualElement { name = "autoMark", pickingMode = PickingMode.Ignore };
        mark.generateVisualContent += ctx =>
        {
            var pen = ctx.painter2D;
            pen.fillColor = mark.resolvedStyle.color;
            float y = mark.contentRect.height / 2;
            for (int i = 0; i < 2; i++)
            {
                float x = i * 10;
                pen.BeginPath();
                pen.MoveTo(new Vector2(x, y - 8));
                if (autoMode == AutoMode.Paused)
                {
                    pen.LineTo(new Vector2(x + 5, y - 8));
                    pen.LineTo(new Vector2(x + 5, y + 8));
                }
                else
                    pen.LineTo(new Vector2(x + 10, y));
                pen.LineTo(new Vector2(x, y + 8));
                pen.ClosePath();
                pen.Fill();
            }
        };
        autoToggle.Add(mark);
        countdownBar = new VisualElement
        {
            name = "autoProgress",
            pickingMode = PickingMode.Ignore,
        };
        continueButton.Add(countdownBar);
    }

    // A prepaid fight is still playable when the unreserved balance is zero.
    // Allow auto to finish the last fight, then wait for a manual restart.
    void RefreshBattleStamina(bool newTurn = false)
    {
        int stamina = StaminaLeft;
        if (newTurn || stamina != shownStamina)
        {
            shownStamina = stamina;
            ShowRound(stamina);
        }
        bool available = !CanContinue || stamina > 0;
        if (newTurn || continueButton.enabledSelf != available)
        {
            continueButton.SetEnabled(available);
            bool mayAutomate = !duel.Finished || (CanContinue && available);
            autoToggle.SetEnabled(mayAutomate && !(waitingVisit && card?.Phantom == true));
            if (!mayAutomate)
                PauseAuto();
            else
                SetAuto(autoMode);
            shownRecovery = -1;
        }
        if (available)
            return;
        int wait = inventory.StaminaWait;
        if (shownRecovery == wait)
            return;
        shownRecovery = wait;
        continueButton.text =
            $"戦闘を続ける\n<color=#ffbd94>スタミナ不足　回復まで {wait / 60}:{wait % 60:00}</color>";
    }

    // All actions, including continuing early, go
    // through the manual battle paths. Timers stop in town; only the choice remains.
    void PauseAuto(bool notify = true) =>
        SetAuto(autoWanted ? AutoMode.Paused : AutoMode.Off, notify);

    void SetAuto(AutoMode mode, bool notifyStop = true)
    {
        bool enabled = mode == AutoMode.Running;
        if (inTown || (enabled && !autoEnabled))
            CancelAutoStopSound();
        // Holding an encounter for its opening cue is silent, including after the title.
        else if (autoEnabled && !enabled && notifyStop)
            autoStopPending = true;
        if (autoMode != mode)
            autoToggle.Q("autoMark").MarkDirtyRepaint();
        autoMode = mode;
        autoToggle.text =
            enabled ? "オート中"
            : autoWanted ? "オートON"
            : "オート";
        autoToggle.EnableInClassList("running", enabled);
        autoToggle.EnableInClassList("paused", mode == AutoMode.Paused);
        autoStartFrame = Time.frameCount;
        bool waiting = enabled && sequence == null && CanContinue;
        autoRemaining = waiting ? AutoContinueDelay : AutoTurnDelay;
        continueButton.EnableInClassList("counting", waiting);
        countdownNumber = 0;
        if (waiting)
            ShowCountdown();
        else
            continueButton.text = "戦闘を続ける";
    }

    void CancelAutoStopSound()
    {
        autoStopPending = false;
        autoStopSound.Stop();
        autoStopSound.clip = null;
    }

    // SetAuto can run more than once when a victory, a lesson and exhaustion
    // coincide. Schedule one gong after the turn and its result cue have settled.
    void TickAutoStopSound()
    {
        if (
            !autoStopPending
            || applicationPaused
            || lostFocus
            || sequence != null
            || intro.Showing
            || arena.Introducing
        )
            return;
        autoStopPending = false;
        static float Remaining(AudioSource source) =>
            source.isPlaying && source.clip ? Mathf.Max(0, source.clip.length - source.time) : 0;
        autoStopSound.clip = clips["battle_end"];
        if (autoStopSound.clip)
            autoStopSound.PlayDelayed(Mathf.Max(Remaining(resultSound), Remaining(revealSound)));
    }

    void ShowCountdown()
    {
        int seconds = Mathf.Clamp(Mathf.CeilToInt(autoRemaining - .0001f), 1, AutoContinueDelay);
        if (countdownNumber != seconds)
        {
            countdownNumber = seconds;
            continueButton.text = $"戦闘を続ける　{seconds}秒";
        }
        countdownBar.style.width = Length.Percent(
            100 * Mathf.Clamp01(autoRemaining / AutoContinueDelay)
        );
    }

    void ContinueBattle()
    {
        if (
            inTown
            || sequence != null
            || !CanContinue
            || StaminaLeft < 1
            || ExplorationBusy
            || ResupplyBeforeContinue()
        )
            return;
        guide.LeaveResult();
        ResetBattle(inventory.Equipment);
    }

    void StopAuto()
    {
        if (autoWanted)
            SetAuto(AutoMode.Off);
    }

    void ManualMove(Move move)
    {
        StopAuto();
        Play(move);
    }

    void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        autoStartFrame = Time.frameCount;
        // After settlement a player may wait here for a point while the app sleeps.
        if (!paused && home == null && (inTown || (runId == null && CanContinue)))
            Cloud?.Refresh();
    }

    void OnApplicationFocus(bool focused)
    {
        lostFocus = !focused && !Application.isBatchMode;
        autoStartFrame = Time.frameCount;
    }

    // Respect a tap begun before the timer ran out, even if the player releases
    // after the deadline. Ask the panel which element holds each pointer instead of
    // counting capture events: a control removed mid-press, such as a guide card,
    // never reports its release, and a stale count would stop auto for good.
    bool HoldingControl()
    {
        var panel = hud.panel;
        if (panel == null)
            return false;
        for (int id = 0; id < PointerId.maxPointers; id++)
            if (panel.GetCapturingElement(id) is VisualElement held && hud.Contains(held))
                return true;
        return false;
    }

    void TickAuto()
    {
        if (
            !autoEnabled
            || ExplorationBusy
            || ShowingArrival
            || sequence != null
            || duel.RivalOpens
            || arena.Introducing
            || skillMenu != null
            || HoldingControl()
            || guide.DialogOpen
            || applicationPaused
            || lostFocus
            || autoStartFrame == Time.frameCount
        )
            return;

        // Capture uses a fixed frame clock. Animation speed never shortens the
        // result screen's three seconds.
        float elapsed = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        autoRemaining -= duel.Finished ? elapsed : elapsed * playbackSpeed;
        if (autoRemaining > .0001f)
        {
            if (duel.Finished)
                ShowCountdown();
            return;
        }
        if (duel.Finished)
            ContinueBattle();
        else
            Play(duel.AutoMove());
    }
}
