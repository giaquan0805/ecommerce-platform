import type { AuthResponse } from "../api/authApi";

const AUTH_KEY = "fashion_ai_auth";

export const getStoredAuth = (): AuthResponse | null => {
	const storedAuth = sessionStorage.getItem(AUTH_KEY);

	if (!storedAuth) {
		return null;
	}

	try {
		const auth = JSON.parse(storedAuth) as AuthResponse;

		if (
			!auth.accessToken ||
			!auth.expiresAt ||
			!(Date.parse(auth.expiresAt) > Date.now())
		) {
			return null;
		}

		return auth;
	} catch {
		return null;
	}
};

export const saveAuth = (auth: AuthResponse) => {
	sessionStorage.setItem(AUTH_KEY, JSON.stringify(auth));
};

export const removeAuth = () => {
	sessionStorage.removeItem(AUTH_KEY);
};
