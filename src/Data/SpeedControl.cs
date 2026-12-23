using UnityEngine;

namespace GantryTool.Data
{
    /// <summary>
    /// Decides what the speed signs show, and what limit the cars really get, for one direction of one road under a gantry.
    ///
    /// The signs follow the traffic: down a step at a time while there's a queue, up again once the cars are moving.
    ///
    /// The real limit goes down with them, but only for a while. A lowered limit can keep a queue going by itself, and no
    /// measurement can tell that queue from any other. So after <see cref="Longest"/> the cars get the road's own limit back
    /// while the signs stay as they are: in a queue they're slower than the signs anyway, and if the limit was what held them
    /// up, they now move off and the signs clear. If the queue is soon back, or never goes, each rest is twice as long.
    /// Times are the game's, in seconds at normal speed: nothing happens while it's paused.
    /// </summary>
    public sealed class SpeedControl
    {
        public const double Settle = 15, Longest = 120, ShortestRest = 60, LongestRest = 1920, Soon = 300;
        public const int MaxStep = 2;

        /// <summary>Steps the signs are lowered by.</summary>
        public int Sign { get; private set; }

        /// <summary>Steps the real limit is lowered by: the same as the signs, or none.</summary>
        public int Step => _real ? Sign : 0;

        public double Rest { get; private set; }

        private float _slow;
        private bool _any, _real;
        private double _changed = double.MinValue, _lowered, _ended = double.MinValue, _movingSince = double.NaN;

        public SpeedControl()
        {
            Rest = ShortestRest;
        }

        /// <param name="slow">How far (%) the cars are under the limit in force now.</param>
        /// <param name="heavy">How far counts as heavy traffic.</param>
        /// <param name="now">Game time in seconds.</param>
        /// <param name="most">The most steps that leave the limit above what the cars are doing.</param>
        public void Update(int slow, int heavy, double now, int most = MaxStep)
        {
            _slow = _any ? Mathf.Lerp(_slow, slow, 0.5f) : slow;
            _any = true;
            bool queue = _slow >= heavy;
            if (queue)
            {
                _movingSince = double.NaN;
            }
            else if (double.IsNaN(_movingSince))
            {
                _movingSince = now;
            }

            if (_real && now >= _lowered + Longest)
            {
                _real = false;
                _ended = now;
                Changed(now);
                return;
            }

            if (now < _changed + Settle)
            {
                return;
            }

            if (queue)
            {
                bool lower = Sign < Mathf.Min(most, MaxStep);
                if (lower)
                {
                    Sign++;
                }

                bool start = !_real && Sign > 0 && now >= _ended + Rest;
                if (start)
                {
                    Rest = now < _ended + Rest + Soon ? System.Math.Min(Rest * 2, LongestRest) : ShortestRest;
                    _lowered = now;
                    _real = true;
                }

                if (lower || start)
                {
                    Changed(now);
                }
            }
            else if (Sign > 0 && now >= _movingSince + Settle)
            {
                Sign--;
                if (Sign == 0 && _real)
                {
                    _real = false;
                    _ended = now;
                }

                Changed(now);
            }
        }

        private void Changed(double now)
        {
            _changed = now;
            _movingSince = double.NaN;
            _any = false; // what was measured against the old limit doesn't count against the new one
        }
    }
}
