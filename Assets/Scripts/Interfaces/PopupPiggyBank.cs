using UnityEngine;
using UnityEngine.UI;

public class PopupPiggyBank : BasePopup
{
	[SerializeField]
	private Text textProgress;

	[SerializeField]
	private Text textPrice;

	[SerializeField]
	private Image imageValue;

	[SerializeField]
	private Button buttonBuy;

	public const int maxGoldAmount = 300;

	private const int iapPackId = 8;

    public override void Start()
    {
       
    }

    public override void Update()
    {
       
    }

    public override void InitView()
    {
       
    }

    /// <summary>
    /// 存钱罐改为钻石购买（原内购价格已移除）。按钮由场景绑定到本方法。
    /// </summary>
    public void BuyWithDiamond()
    {
        AudioManager.instance.clickSound.Play();

        if (!GameManager.instance.SubDiamond(Config.PiggyBankPrice))
        {
            UiToast.Show("钻石不足，还差 " + (Config.PiggyBankPrice - GameManager.instance.diamondValue) + " 颗");
            return;
        }

        GameManager.instance.AddCoin(maxGoldAmount);
        AudioManager.instance.rewardDone.Play();
        UiToast.Show("存钱罐已开启，获得 " + maxGoldAmount + " 金币");
        HideView();
    }
}
