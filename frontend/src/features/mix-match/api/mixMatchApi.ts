import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type MixMatchResponse = components["schemas"]["MixMatchResponse"];

export const getMixMatch = async (
	productId: number | string,
	variantId: number | string,
) => {
	const response = await axiosClient.get<MixMatchResponse>(
		`/api/ai/mix-match/${productId}`,
		{
			params: { variantId },
		},
	);

	return response.data;
};
