import { useState, useEffect, useCallback } from "react";
import type { ReactNode } from "react";
import { useQueryClient } from "@tanstack/react-query";

import { AuthContext } from "./AuthContext";
import type { AuthResponse } from "../api/authApi";
import { getStoredAuth, saveAuth, removeAuth } from "../utils/authStorage";

type AuthProviderProps = {
	children: ReactNode;
};

export const AuthProvider = ({ children }: AuthProviderProps) => {
	const [user, setUser] = useState<AuthResponse | null>(getStoredAuth);

	const queryClient = useQueryClient();

	const loginUser = (auth: AuthResponse) => {
		queryClient.clear();
		saveAuth(auth);
		setUser(auth);
	};

	const logoutUser = useCallback(() => {
		removeAuth();
		setUser(null);
		queryClient.clear();
	}, [queryClient]);

	useEffect(() => {
		window.addEventListener("auth:expired", logoutUser);

		return () => {
			window.removeEventListener("auth:expired", logoutUser);
		};
	}, [logoutUser]);

	useEffect(() => {
		if (!user?.expiresAt) {
			return;
		}

		const remainingTime = Date.parse(user.expiresAt) - Date.now();

		const timeoutId = window.setTimeout(logoutUser, Math.max(0, remainingTime));

		return () => window.clearTimeout(timeoutId);
	}, [user?.expiresAt, logoutUser]);

	return (
		<AuthContext.Provider
			value={{
				user,
				isAuthenticated: Boolean(user?.accessToken),
				loginUser,
				logoutUser,
			}}
		>
			{children}
		</AuthContext.Provider>
	);
};
