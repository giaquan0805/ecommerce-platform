import { createContext, useContext } from "react";
import type { AuthResponse } from "../api/authApi";

type AuthContextType = {
	user: AuthResponse | null;
	isAuthenticated: boolean;
	loginUser: (auth: AuthResponse) => void;
	logoutUser: () => void;
};

export const AuthContext = createContext<AuthContextType | undefined>(
	undefined,
);

export const useAuth = () => {
	const context = useContext(AuthContext);

	if (!context) {
		throw new Error("useAuth must be used within AuthProvider");
	}

	return context;
};
