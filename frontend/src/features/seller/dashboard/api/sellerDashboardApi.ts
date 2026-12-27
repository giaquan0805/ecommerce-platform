import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type SellerDashboardResponse = components["schemas"]["SellerDashboardResponse"];

export const sellerDashboardApi = {
	getDashboard: async (shopId: string) => {
		const response = await axiosClient.get<SellerDashboardResponse>(
			`/api/seller/shops/${shopId}/dashboard`,
		);

		return response.data;
	},
};
