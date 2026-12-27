using System;
using Game.Ship;
using Unity.Netcode;

namespace Game.Player
{
    /// <summary><see cref="StockState"/>를 네트워크로 보내는 모양.</summary>
    public struct StockNet : INetworkSerializeByMemcpy, IEquatable<StockNet>
    {
        public int Sold;
        public double RefillAt;

        public bool Equals(StockNet other) => Sold == other.Sold && RefillAt.Equals(other.RefillAt);
    }

    /// <summary>
    /// 플레이어별 상점 재고. 상품 번호마다 하나이고, 아직 산 적 없는 상품은 목록에 없다 (= 가득).
    /// 규칙은 <see cref="StockRules"/>. 리필은 시각 비교라 채울 때 보낼 것이 없다. 죽어도 그대로다.
    /// 실행: 바꾸기 서버, 읽기 서버와 소유자 (남의 재고는 볼 일이 없어 보내지 않는다).
    /// </summary>
    public sealed class PlayerShopStock : NetworkBehaviour
    {
        private readonly NetworkList<StockNet> _states = new NetworkList<StockNet>(null, NetworkVariableReadPermission.Owner);

        /// <summary>지금 살 수 있는 개수. 재고가 없는 상품(영구 상품)이면 제한 없음. 실행: 서버, 소유자.</summary>
        public int Left(int index, ShopProduct product) =>
            product.HasStock ? StockRules.Left(StateOf(index), product.Stock, Now) : int.MaxValue;

        /// <summary>리필까지 남은 초. 품절이 아니면 0. 실행: 서버, 소유자.</summary>
        public int SecondsLeft(int index, ShopProduct product) =>
            product.HasStock ? StockRules.SecondsLeft(StateOf(index), product.Stock, Now) : 0;

        /// <summary>하나 팔렸다. 실행: 서버.</summary>
        public void ServerTake(int index, ShopProduct product)
        {
            if (!IsServer || !product.HasStock) return;
            StockState next = StockRules.Take(StateOf(index), product.Stock, product.RefillSeconds, Now);
            while (_states.Count <= index) _states.Add(default);
            _states[index] = new StockNet { Sold = next.Sold, RefillAt = next.RefillAt };
        }

        /// <summary>재고 상태 전부 (재접속용 사본). 실행: 서버.</summary>
        public StockNet[] ServerSnapshot()
        {
            var states = new StockNet[_states.Count];
            for (int i = 0; i < states.Length; i++) states[i] = _states[i];
            return states;
        }

        /// <summary>재고 상태를 되돌린다. 리필은 서버 시각이라 나가 있던 동안도 흐른다. 실행: 서버.</summary>
        public void ServerRestore(StockNet[] states)
        {
            if (!IsServer) return;
            _states.Clear();
            foreach (StockNet state in states) _states.Add(state);
        }

        private double Now => NetworkManager.ServerTime.Time;

        private StockState StateOf(int index)
        {
            if (index >= _states.Count) return default;
            StockNet s = _states[index];
            return new StockState(s.Sold, s.RefillAt);
        }
    }
}
