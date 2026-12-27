import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type AdminDashboardResponse = components["schemas"]["AdminDashboardResponse"];

export const adminDashboardApi = {
	getDashboard: async () => {
		const response = await axiosClient.get<AdminDashboardResponse>(
			"/api/admin/dashboard",
		);

		return response.data;
	},
};
