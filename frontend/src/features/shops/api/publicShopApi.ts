import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type ShopDetailResponse = components["schemas"]["ShopDetailResponse"];

export const getShopById = async (id: string) => {
	const response = await axiosClient.get<ShopDetailResponse>(
		`/api/Shops/${id}`,
	);

	return response.data;
};
