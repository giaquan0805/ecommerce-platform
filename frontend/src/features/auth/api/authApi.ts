import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type LoginRequest = components["schemas"]["LoginRequest"];

export type RegisterRequest = components["schemas"]["RegisterRequest"];

export type AuthResponse = components["schemas"]["AuthResponse"];

export type RegisterResponse = components["schemas"]["RegisterResponse"];

export const login = async (request: LoginRequest) => {
	const response = await axiosClient.post<AuthResponse>(
		"/api/Auth/login",
		request,
	);

	return response.data;
};

export const register = async (request: RegisterRequest) => {
	const response = await axiosClient.post<RegisterResponse>(
		"/api/Auth/register",
		request,
	);

	return response.data;
};
