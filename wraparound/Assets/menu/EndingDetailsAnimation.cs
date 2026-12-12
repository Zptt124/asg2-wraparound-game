using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndingDetailsAnimation : MonoBehaviour
{
    public GameObject check1;
    public GameObject check2;
    public GameObject check3;

    public float delayTime = 0.8f;

    void Start()
    {
        check1.SetActive(false);
        check2.SetActive(false);
        check3.SetActive(false);

        StartCoroutine(ShowCheckMarks());
    }

    IEnumerator ShowCheckMarks()
    {
        yield return new WaitForSecondsRealtime(delayTime);
        check1.SetActive(true);

        yield return new WaitForSecondsRealtime(delayTime);
        check2.SetActive(true);

        yield return new WaitForSecondsRealtime(delayTime);
        check3.SetActive(true);
    }
}
