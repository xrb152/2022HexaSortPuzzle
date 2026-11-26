using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BottomCell : MonoBehaviour
{
    [HideInInspector]
    public int row;

    [HideInInspector]
    public int column;

    //[HideInInspector]
    public HexaColumn hexaColumn;

    public MeshRenderer meshRenderer;

    public Material cellMaterial;

    public Material cellSelectedMaterial;

    public Material lockMaterial;

    public GameObject lockObj;

    public bool isLock;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void CreateColumn()
    {
        hexaColumn = GameManager.instance.poolManager.GetHexaColumn();
        hexaColumn.InitColumn();
        hexaColumn.transform.SetParent(transform);
        hexaColumn.transform.localPosition = Vector3.zero;
        hexaColumn.currentBottomCell = this;
    }

    public void InitBottomCell(bool isLockCell)
    {
        nearCellList = new List<BottomCell>();
        UnSelectCell();
        isLock = isLockCell;

        if (isLock)
            LockCell();
        else
            OpenCell();
    }

    public void ClearBottomCell()
    {
        hexaColumn = null;
    }    

    public void SelectCell()
    {
        meshRenderer.material = cellSelectedMaterial;
        meshRenderer.transform.localPosition = new Vector3(0, 0.25f, 0);
    }

    public void UnSelectCell()
    {
        meshRenderer.material = cellMaterial;
        meshRenderer.transform.localPosition = new Vector3(0, 0.0f, 0);
    }

    private void LockCell()
    {
        meshRenderer.material = lockMaterial;
        lockObj.SetActive(true);
    }

    private void OpenCell()
    {
        isLock = false;
        meshRenderer.material = cellMaterial;
        lockObj.SetActive(false);
    }

    public void UnLockCell()
    {
        if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
            return;

        WatchAds();
    }

    public LayerMask bottomMask;

    public List<BottomCell> nearCellList;

    public void GetNearCells()
    {
        nearCellList.Clear();

        for(int i = 0; i < 6; i++)
        {
            Ray ray = new Ray(transform.position, Quaternion.Euler(0, 60.0f * i, 0) * transform.forward);
            RaycastHit hitData;

            if (Physics.Raycast(ray, out hitData, 1.5f, bottomMask))
            {
                //Debug.Log("HIT " + hitData.transform.name);
                BottomCell nearCell = hitData.transform.GetComponent<BottomCell>();
                if(nearCell.hexaColumn.hexaCellList.Count > 0 && nearCell.hexaColumn.topColorID == hexaColumn.topColorID && nearCell.hexaColumn.topColorID != -1)
                {
                    nearCellList.Add(hitData.transform.GetComponent<BottomCell>());
                    //hitData.transform.GetComponent<BottomCell>().SelectCell();
                }
                
            }
        }

    }

    public void WatchAds()
    {
        AudioManager.instance.clickSound.Play();
        AdManager adManager = AdManager.Instance;
        if (adManager == null)
        {
            Debug.LogWarning("[广告] AdManager 未初始化，无法播放激励视频");
            return;
        }
        adManager.ShowRewardedVideoAd(EarnReward, OnAdFailed);
    }

    private void OnAdFailed(string message)
    {
        Debug.LogWarning($"[广告] 激励视频播放失败：{message}");
    }

    public void EarnReward()
    {
        AudioManager.instance.rewardDone.Play();
        isLock = false;
        meshRenderer.material = cellMaterial;
        lockObj.SetActive(false);
    }

}
