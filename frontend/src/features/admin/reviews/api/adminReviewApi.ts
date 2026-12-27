import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type PagedReviewResponse =
	components["schemas"]["PagedResultOfAdminReviewResponse"];

interface ReviewQuery {
	Page: number;
	PageSize: number;
	ShopId?: string;
	ProductId?: string;
	Rating?: number;
	IsHidden?: boolean;
}

export const adminReviewApi = {
	getReviews: async (params: ReviewQuery) => {
		const response = await axiosClient.get<PagedReviewResponse>(
			"/api/admin/reviews",
			{ params },
		);

		return response.data;
	},

	hideReview: async (id: string) => {
		await axiosClient.patch(`/api/admin/reviews/${id}/hide`);
	},

	unhideReview: async (id: string) => {
		await axiosClient.patch(`/api/admin/reviews/${id}/unhide`);
	},
};
