import { useQuery } from "@tanstack/react-query";
import { getMixMatch } from "../api/mixMatchApi";

export const useMixMatch = (
	productId: number | string,
	variantId: number | string,
) => {
	return useQuery({
		queryKey: ["mix-match", productId, variantId],
		queryFn: () => getMixMatch(productId, variantId),
	});
};
