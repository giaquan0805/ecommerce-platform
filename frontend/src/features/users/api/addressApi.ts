import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type UserAddressResponse = components["schemas"]["UserAddressResponse"];

export type CreateUserAddressRequest =
	components["schemas"]["CreateUserAddressRequest"];

export const getAddresses = async () => {
	const response = await axiosClient.get<UserAddressResponse[]>(
		"/api/users/me/addresses",
	);

	return response.data;
};

export const createAddress = async (request: CreateUserAddressRequest) => {
	const response = await axiosClient.post<UserAddressResponse>(
		"/api/users/me/addresses",
		request,
	);

	return response.data;
};
