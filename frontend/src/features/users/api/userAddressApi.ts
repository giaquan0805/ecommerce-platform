import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

type UserAddressResponse = components["schemas"]["UserAddressResponse"];

type CreateUserAddressRequest =
	components["schemas"]["CreateUserAddressRequest"];

type UpdateUserAddressRequest =
	components["schemas"]["UpdateUserAddressRequest"];

export const userAddressApi = {
	getAddresses: async () => {
		const response = await axiosClient.get<UserAddressResponse[]>(
			"/api/users/me/addresses",
		);

		return response.data;
	},

	getAddressById: async (id: string) => {
		const response = await axiosClient.get<UserAddressResponse>(
			`/api/users/me/addresses/${id}`,
		);

		return response.data;
	},

	createAddress: async (request: CreateUserAddressRequest) => {
		const response = await axiosClient.post<UserAddressResponse>(
			"/api/users/me/addresses",
			request,
		);

		return response.data;
	},

	updateAddress: async (id: string, request: UpdateUserAddressRequest) => {
		const response = await axiosClient.put<UserAddressResponse>(
			`/api/users/me/addresses/${id}`,
			request,
		);

		return response.data;
	},

	deleteAddress: async (id: string) => {
		await axiosClient.delete(`/api/users/me/addresses/${id}`);
	},

	setDefaultAddress: async (id: string) => {
		await axiosClient.patch(`/api/users/me/addresses/${id}/default`);
	},
};
