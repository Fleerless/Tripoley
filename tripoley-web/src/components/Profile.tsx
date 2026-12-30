import { useState } from "react";
import type { ProfileResponse } from "../api/contracts";
import { deleteAccount } from "../api/session";
import { ACHIEVEMENT_INFO } from "../lib/achievements";
import { useProfile } from "../useProfile";
import { features } from "../native/features";
import { Avatar, AvatarDialog } from "./AvatarPicker";
import { RefillDialog } from "./RefillDialog";

function winRate(profile: ProfileResponse): string {
  if (profile.pokerHandsPlayed === 0) return "-";
  return `${Math.round((profile.pokerHandsWon / profile.pokerHandsPlayed) * 100)}%`;
}

export function Profile({ onBack, onSessionChanged }: { onBack: () => void; onSessionChanged: () => void }) {
  const { profile, loadError, saveError, saving, save, reload } = useProfile(onSessionChanged);

  return (
    <div className="screen">
      <div className="panel">
        <div className="whoami">
          <h3>profile</h3>
          <button className="link-btn" onClick={onBack}>
            back
          </button>
        </div>
        {loadError && <span className="field-error">{loadError}</span>}
        {!profile && !loadError && <p className="muted">loading...</p>}
        {profile && (
          <ProfileBody
            profile={profile}
            saveError={saveError}
            saving={saving}
            save={save}
            reload={reload}
            onSessionChanged={onSessionChanged}
          />
        )}
      </div>
    </div>
  );
}

function ProfileBody({
  profile,
  saveError,
  saving,
  save,
  reload,
  onSessionChanged,
}: {
  profile: ProfileResponse;
  saveError: string | null;
  saving: boolean;
  save: (username: string, avatarKey: string | null) => Promise<boolean>;
  reload: () => Promise<void>;
  onSessionChanged: () => void;
}) {
  const [username, setUsername] = useState(profile.username);
  const [avatarKey, setAvatarKey] = useState(profile.avatarKey);
  const [pickingAvatar, setPickingAvatar] = useState(false);
  const [refilling, setRefilling] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const dirty = username.trim() !== profile.username || avatarKey !== profile.avatarKey;
  const unlockedCount = profile.achievements.filter((a) => a.unlocked).length;

  const confirmDelete = async () => {
    setDeleting(true);
    setDeleteError(null);
    try {
      await deleteAccount();
      onSessionChanged();
    } catch (e) {
      setDeleteError(e instanceof Error ? e.message : String(e));
      setDeleting(false);
    }
  };

  return (
    <>
      <div className="profile-identity">
        <button
          type="button"
          className="avatar-trigger"
          aria-label="change avatar"
          onClick={() => setPickingAvatar(true)}
        >
          <Avatar avatarKey={avatarKey} size={56} />
          <span className="avatar-edit" aria-hidden="true">
            ✎
          </span>
        </button>
        <div className="profile-identity-fields">
          <label className="field-label" htmlFor="profile-username">
            username
          </label>
          <input
            id="profile-username"
            value={username}
            maxLength={20}
            onChange={(e) => setUsername(e.target.value)}
          />
          <span className="muted">{profile.email ?? "No email on file"}</span>
        </div>
      </div>

      <div className="profile-bank-row">
        <div className="profile-bank">
          <span className="field-label">bank</span>
          <strong>{profile.chipBalance} chips</strong>
        </div>
        {features().buyChips && (
          <button className="btn-start" onClick={() => setRefilling(true)}>
            buy chips
          </button>
        )}
      </div>

      {saveError && <span className="field-error">{saveError}</span>}
      <button
        className="btn-primary"
        disabled={!dirty || saving}
        onClick={() => void save(username.trim(), avatarKey)}
      >
        {saving ? "saving..." : "save changes"}
      </button>

      <dl className="stat-grid">
        <div>
          <dt>games played</dt>
          <dd>{profile.gamesPlayed}</dd>
        </div>
        <div>
          <dt>poker win rate</dt>
          <dd>{winRate(profile)}</dd>
        </div>
        <div>
          <dt>poker hands won</dt>
          <dd>{profile.pokerHandsWon}</dd>
        </div>
        <div>
          <dt>michigan rounds won</dt>
          <dd>{profile.michiganRoundsWon}</dd>
        </div>
      </dl>

      <h3>
        achievements ({unlockedCount}/{profile.achievements.length})
      </h3>
      <ul className="achievement-list">
        {profile.achievements.map((achievement) => {
          const info = ACHIEVEMENT_INFO[achievement.type];
          return (
            <li key={achievement.type} className={achievement.unlocked ? "achievement unlocked" : "achievement"}>
              <strong>
                {info.title}
                {achievement.unlocked && (
                  <span className="achievement-check" role="img" aria-label="unlocked">
                    ✓
                  </span>
                )}
              </strong>
              <span className="muted">{info.description}</span>
              <span className="achievement-reward">+{achievement.reward} chips</span>
            </li>
          );
        })}
      </ul>

      {refilling && features().buyChips && (
        <RefillDialog
          onClose={() => {
            setRefilling(false);
            void reload();
          }}
        />
      )}

      {pickingAvatar && (
        <AvatarDialog
          options={profile.availableAvatars}
          value={avatarKey}
          onSelect={(key) => {
            setAvatarKey(key);
            setPickingAvatar(false);
          }}
          onClose={() => setPickingAvatar(false)}
        />
      )}

      <div className="danger-zone">
        <h3>delete account</h3>
        <p className="muted">
          Permanently deletes your account, chip balance, stats and achievements. This cannot be undone.
        </p>
        {deleteError && <span className="field-error">{deleteError}</span>}
        {confirmingDelete ? (
          <div className="danger-confirm">
            <button className="btn-danger" disabled={deleting} onClick={() => void confirmDelete()}>
              {deleting ? "deleting..." : "delete forever"}
            </button>
            <button disabled={deleting} onClick={() => setConfirmingDelete(false)}>
              cancel
            </button>
          </div>
        ) : (
          <button className="btn-danger" onClick={() => setConfirmingDelete(true)}>
            delete my account
          </button>
        )}
      </div>
    </>
  );
}
