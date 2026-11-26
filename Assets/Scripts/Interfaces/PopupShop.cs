using UnityEngine;

public class PopupShop : BaseView
{
	
	public PopupQuestGiftReward giftReward;

	/// <summary>新手礼包条目，每个账号只能购买一次，买过之后隐藏</summary>
	public GameObject starterPack;

	const string StarterPackKey = "StarterPackBought";


    public override void Start()
    {
        
    }

    public override void Update()
    {
        
    }

    public override void InitView()
    {
        if (starterPack != null && HasBoughtStarterPack())
            starterPack.SetActive(false);
    }

    bool HasBoughtStarterPack()
    {
        return PlayerPrefs.GetInt(StarterPackKey, 0) == 1;
    }

    /// <summary>
    /// 商店购买入口：所有商品改为「钻石购买」。
    /// 钻石没有充值渠道，只能通过看激励视频获得（顶栏钻石加号 / 设置页 / 金币不足弹窗）。
    /// 方法签名必须保留：场景 Game.unity 的商品按钮绑定 PurchaseItem(int)，PopupLose 的失败礼包也直接调用本方法。
    /// </summary>
    public void BuyIAPPackage(Config.IAPPackageID packageID)
    {
        AudioManager.instance.clickSound.Play();

        if (packageID == Config.IAPPackageID.start_pack && HasBoughtStarterPack())
        {
            UiToast.Show("新手礼包每个账号限购一次");
            return;
        }

        int price = Config.GetDiamondPrice(packageID);
        int diamond = GameManager.instance.diamondValue;

        if (diamond < price)
        {
            UiToast.Show(string.Format("钻石不足，还差 {0} 颗，看广告可获得钻石", price - diamond));
            return;
        }

        if (!GameManager.instance.SubDiamond(price))
            return;

        if (AudioManager.instance.rewardDone != null)
            AudioManager.instance.rewardDone.Play();

        BuySuccesss(packageID);
    }

    /// <summary>
    /// 发放商品奖励。该逻辑与支付渠道无关，接入抖音虚拟支付后在下单成功回调里调用即可。
    /// </summary>
    public void BuySuccesss(Config.IAPPackageID packageID)
    {
        switch (packageID)
        {
            case Config.IAPPackageID.start_pack:
                GameManager.instance.AddCoin(500);
                GameManager.instance.AddHammerBooster(2);
                GameManager.instance.AddMoveBooster(2);
                GameManager.instance.AddShuffleBooster(2);

                // 每个账号限购一次：记录并隐藏条目
                PlayerPrefs.SetInt(StarterPackKey, 1);
                PlayerPrefs.Save();
                if (starterPack != null)
                    starterPack.SetActive(false);
                break;

            case Config.IAPPackageID.coin_150:
                GameManager.instance.AddCoin(150);
                break;

            case Config.IAPPackageID.coin_700:
                GameManager.instance.AddCoin(700);
                break;

            case Config.IAPPackageID.coin_1800:
                GameManager.instance.AddCoin(1800);
                break;

            case Config.IAPPackageID.coin_4000:
                GameManager.instance.AddCoin(4000);
                break;

            case Config.IAPPackageID.coin_7000:
                GameManager.instance.AddCoin(7000);
                break;

            case Config.IAPPackageID.coin_15000:
                GameManager.instance.AddCoin(15000);
                break;

            case Config.IAPPackageID.live_30:
                GameManager.instance.livesManager.GiveInifinite(30);
                break;

            case Config.IAPPackageID.live_1day:
                GameManager.instance.livesManager.GiveInifinite(24*60);
                break;

            case Config.IAPPackageID.live_7day:
                GameManager.instance.livesManager.GiveInifinite(7 * 24 * 60);
                break;

            case Config.IAPPackageID.hammer_2:
                GameManager.instance.AddHammerBooster(2);
                break;

            case Config.IAPPackageID.hammer_30:
                GameManager.instance.AddHammerBooster(30);
                break;

            case Config.IAPPackageID.move_4:
                GameManager.instance.AddMoveBooster(4);
                break;

            case Config.IAPPackageID.move_40:
                GameManager.instance.AddMoveBooster(40);
                break;

            case Config.IAPPackageID.shuffle_10:
                GameManager.instance.AddShuffleBooster(10);
                break;

            case Config.IAPPackageID.shuffle_60:
                GameManager.instance.AddShuffleBooster(60);
                break;
            case Config.IAPPackageID.special_offer:
                GameManager.instance.AddCoin(500);
                GameManager.instance.AddHammerBooster(2);
                GameManager.instance.AddMoveBooster(2);
                GameManager.instance.AddShuffleBooster(2);
                break;
        }
    }

    /// <summary>
    /// 原「恢复购买」入口，现改为看广告领钻石（项目已无内购，不再有可恢复的订单）。
    /// </summary>
    public void Restore()
    {
        AudioManager.instance.clickSound.Play();
        AdConfirm.Show(() =>
        {
            GameManager.instance.AddDiamond(Config.DiamondPerAd);
            UiToast.Show("钻石 +" + Config.DiamondPerAd);
        });
    }

    public void PurchaseItem(int index)
    {
        BuyIAPPackage((Config.IAPPackageID)index);
      
    }

}
