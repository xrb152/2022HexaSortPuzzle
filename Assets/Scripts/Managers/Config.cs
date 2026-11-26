using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Config
{
    #region IAP

    public enum IAPPackageID
    {
        start_pack,
        NoAds,
        coin_150,
        coin_700,
        coin_1800,
        coin_4000,
        coin_7000,
        coin_15000,
        live_30,
        live_1day,
        live_7day,
        hammer_2,
        move_4,
        shuffle_10,
        hammer_30,
        move_40,
        shuffle_60,
        special_offer
    }

    #endregion

    #region 钻石

    /// <summary>看一次激励视频获得的钻石数</summary>
    public const int DiamondPerAd = 10;

    /// <summary>首次进入游戏赠送的钻石</summary>
    public const int DiamondFirstGift = 20;

    /// <summary>存钱罐（钻石购买）价格</summary>
    public const int PiggyBankPrice = 60;

    /// <summary>商品对应的钻石价格。全部商品只能用钻石购买，钻石只能看广告获得。</summary>
    public static int GetDiamondPrice(IAPPackageID id)
    {
        switch (id)
        {
            case IAPPackageID.start_pack: return 50;
            case IAPPackageID.NoAds: return 80;

            case IAPPackageID.coin_150: return 30;
            case IAPPackageID.coin_700: return 120;
            case IAPPackageID.coin_1800: return 280;
            case IAPPackageID.coin_4000: return 560;
            case IAPPackageID.coin_7000: return 900;
            case IAPPackageID.coin_15000: return 1800;

            case IAPPackageID.live_30: return 30;
            case IAPPackageID.live_1day: return 90;
            case IAPPackageID.live_7day: return 300;

            case IAPPackageID.hammer_2: return 40;
            case IAPPackageID.move_4: return 60;
            case IAPPackageID.shuffle_10: return 80;
            case IAPPackageID.hammer_30: return 300;
            case IAPPackageID.move_40: return 400;
            case IAPPackageID.shuffle_60: return 500;

            case IAPPackageID.special_offer: return 100;
            default: return 99999;
        }
    }

    #endregion
}
