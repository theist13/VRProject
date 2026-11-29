using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DummyUnit : MonoBehaviour
{
    [SerializeField] private ScoreManager scoreManager;
    private Animator anim;
    private bool canPlaynimation = true;
    private float animationCooldown = 2.0f; // Cooldown in seconds for each animation
    public int MaxHp;
    private int currentHp;

    [SerializeField] private Image hpBar;
    // Start is called before the first frame update
    void Start()
    {
        anim = GetComponent<Animator>();
        currentHp = MaxHp;
        hpBar.fillAmount = ((float)currentHp / (float)MaxHp);
    }


    public void HitHead()
    {
        if (canPlaynimation)
        {
            TakeDamage(2);
        }
    }
    public void HitBody()
    {
        if (canPlaynimation)
        {
            TakeDamage(1);
        }
    }
    private void ResetAllTriggers()
    {
        foreach (var param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger)
            {
                anim.ResetTrigger(param.name);
            }
        }
    }
    private IEnumerator CooldownAnimation()
    {
        canPlaynimation = false;
        yield return new WaitForSeconds(animationCooldown); // Wait for the cooldown
        canPlaynimation = true;
    }
    private IEnumerator DelayForGetup()
    {
        yield return new WaitForSeconds(animationCooldown);
        currentHp = MaxHp;
        anim.SetTrigger("Getup");
        anim.ResetTrigger("Knock");
        canPlaynimation = true;
        hpBar.fillAmount = ((float)currentHp / (float)MaxHp);
    }
    private void TakeDamage(int amount)
    {
        ResetAllTriggers();
        currentHp -= amount;
        hpBar.fillAmount = ((float)currentHp / (float)MaxHp);
        if (currentHp <= 0)
        {
            scoreManager.BoxingScore++;
            scoreManager.OnUpdateScore();
            anim.SetTrigger("Knock");
            canPlaynimation = false;
            StartCoroutine(DelayForGetup());
        }
        else
        {
            if (amount == 2)
            {
                anim.SetTrigger("HitHead");
                StartCoroutine(CooldownAnimation());
            }
            if (amount == 1)
            {
                anim.SetTrigger("HitBody");
                StartCoroutine(CooldownAnimation());
            }
        }

    }
}
