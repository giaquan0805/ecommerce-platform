import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type SellerReviewResponse =
	components["schemas"]["PagedResultOfSellerReviewResponse"];

interface ReviewQuery {
	Page: number;
	PageSize: number;
	Rating?: number;
	IsHidden?: boolean;
	ProductId?: string;
}

export const sellerReviewApi = {
	getReviews: async (shopId: string, params: ReviewQuery) => {
		const response = await axiosClient.get<SellerReviewResponse>(
			`/api/seller/shops/${shopId}/reviews`,
			{ params },
		);

		return response.data;
	},
};
