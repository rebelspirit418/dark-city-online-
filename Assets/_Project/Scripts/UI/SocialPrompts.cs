using DarkCity.Net;
using DarkCity.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkCity.UI
{
    /// <summary>Party and duel prompts (Y accept / N decline), party member list and duel banner.</summary>
    public class SocialPrompts : MonoBehaviour
    {
        string _partyFrom, _duelFrom, _duelBanner;
        PartyStateMsg _party;
        float _bannerUntil;

        void OnEnable()
        {
            var n = NetClient.Instance;
            if (!n) return;
            n.PartyInviteReceived += h => _partyFrom = h;
            n.DuelChallengeReceived += h => _duelFrom = h;
            n.PartyStateReceived += p => _party = p;
            n.DuelStateReceived += d =>
            {
                _duelBanner = d.state == "started" ? $"DUEL vs {d.opponentHandle}" : $"DUEL OVER - winner: {d.winner ?? "none"}";
                _bannerUntil = Time.unscaledTime + (d.state == "started" ? 3f : 5f);
            };
        }

        void Update()
        {
            var k = Keyboard.current;
            var n = NetClient.Instance;
            if (k == null || !n || UiState.AnyOpen) return;
            if (_partyFrom != null && (k.yKey.wasPressedThisFrame || k.nKey.wasPressedThisFrame)) { n.RespondParty(k.yKey.wasPressedThisFrame); _partyFrom = null; }
            else if (_duelFrom != null && (k.yKey.wasPressedThisFrame || k.nKey.wasPressedThisFrame)) { n.RespondDuel(k.yKey.wasPressedThisFrame); _duelFrom = null; }
        }

        void OnGUI()
        {
            UiState.EnsureStyles();
            float x = Screen.width - 320;
            if (_partyFrom != null) GUI.Label(new Rect(x, 120, 300, 50), $"{_partyFrom} invites you to a party.  [Y] / [N]", UiState.Text);
            else if (_duelFrom != null) GUI.Label(new Rect(x, 120, 300, 50), $"{_duelFrom} challenges you to a duel.  [Y] / [N]", UiState.Text);
            if (_party != null && _party.members.Length > 0)
            {
                GUI.Label(new Rect(x, 180, 300, 24), "PARTY", UiState.Text);
                for (int i = 0; i < _party.members.Length; i++)
                    GUI.Label(new Rect(x, 204 + i * 22, 300, 22), $"{_party.members[i].handle}  lv {_party.members[i].level}{(_party.members[i].id == _party.leader ? "  (lead)" : "")}", UiState.Text);
            }
            if (_duelBanner != null && Time.unscaledTime < _bannerUntil)
                GUI.Label(new Rect(Screen.width / 2f - 200, Screen.height * 0.25f, 400, 40), _duelBanner, UiState.Title);
        }
    }
}
