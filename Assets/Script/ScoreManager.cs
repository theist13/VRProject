using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    // Start is called before the first frame update
    public int DropboxScore;
    public int BoxingScore;
    public Transform startPosHolder;
    public TextMeshProUGUI textMeshPro;
    void Start()
    {
        DropboxScore = 0;
        textMeshPro.text = $"Drop Box Score : {DropboxScore} \n Boxing Score : {BoxingScore}";
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Interacable")
        {
            DropboxScore++;
            other.transform.position = startPosHolder.position;
            OnUpdateScore();
        }
    }

    public void OnUpdateScore()
    {
        textMeshPro.text = $"Drop Box Score : {DropboxScore} \n Boxing Score : {BoxingScore}";
    }
}
