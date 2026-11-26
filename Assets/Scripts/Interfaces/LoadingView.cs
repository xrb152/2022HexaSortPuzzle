using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LoadingView : MonoBehaviour
{
    public Image loadingBar;

    public float timeLoading;

    // Loading 播完后才显示的界面（Canvas2 侧边栏按钮等）
    public GameObject showAfterLoading;

    private float timer;

    // 兜底：即使场景里 Canvas2 被保存成了激活状态，也强制在 Loading 期间隐藏。
    // （之前只改场景 m_IsActive，Unity 编辑器若存了一次旧数据就会把状态写回去）
    void Awake()
    {
        if (showAfterLoading == null)
            showAfterLoading = GameObject.Find("Canvas2");

        if (showAfterLoading != null && showAfterLoading.activeSelf)
            showAfterLoading.SetActive(false);
    }

    // Start is called before the first frame update
    void Start()
    {
        timer = 0.0f;

        if (loadingBar != null)
            loadingBar.fillAmount = 0f;
    }

    // Update is called once per frame
    void Update()
    {
        if (timer + Time.deltaTime < timeLoading)
        {
            timer += Time.deltaTime;
            loadingBar.fillAmount = (float)timer / (float)timeLoading;
        }
        else
            OpenGame();
    }

    void OpenGame()
    {
        GameManager.instance.LoadGame();

        if (showAfterLoading != null)
            showAfterLoading.SetActive(true);

        gameObject.SetActive(false);
    }
}
