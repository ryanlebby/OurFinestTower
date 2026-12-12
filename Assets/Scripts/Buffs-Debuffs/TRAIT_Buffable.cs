using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TRAIT_Buffable : MonoBehaviour
{

    public List<TimedBuff> CurrentBuffs = new List<TimedBuff>();

    void Update()
    {
        //if (Game.isPaused)
        //    return;

        Tick(Time.deltaTime);
    }

    public void AddBuff(TimedBuff buff)
    {
        CurrentBuffs.Add(buff);
        buff.Activate();
    }

    /// <summary>Advances every buff by delta seconds and removes the ones that have ended.</summary>
    public void Tick(float delta)
    {
        foreach (TimedBuff buff in CurrentBuffs.ToArray())
        {
            buff.Tick(delta);
            if (buff.IsFinished)
                CurrentBuffs.Remove(buff);
        }
    }

    /// <summary>Ends every active buff now (for example when a pooled unit is reused).</summary>
    public void ClearAll()
    {
        foreach (TimedBuff buff in CurrentBuffs.ToArray())
            buff.End();
        CurrentBuffs.Clear();
    }
}
