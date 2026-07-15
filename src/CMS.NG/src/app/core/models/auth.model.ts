/** Credentials posted to POST /api/Auth/login. */
export interface LoginRequest {
  userId: string;
  password: string;
}

/**
 * Signed-in user profile returned by the login endpoint and kept in session storage.
 * Roles are not stored separately — they are read from the JWT carried in accessToken.
 */
export interface AuthProfile {
  userId: string;
  userName: string;
  accessToken: string;
}

/** Body of PUT /api/Auth/profile — only UserName is editable; the user is taken from the JWT. */
export interface UpdateProfileRequest {
  userName: string;
}

/** Response from PUT /api/Auth/profile: the signed-in user's UserId and updated UserName. */
export interface ProfileResponse {
  userId: string;
  userName: string;
}

/**
 * Body of POST /api/Auth/change-password. The user is taken from the JWT; no hash is ever sent.
 * The backend re-verifies the current password, complexity, and the new/confirm match.
 */
export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}
