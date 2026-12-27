import { useMutation, useQuery } from "@tanstack/react-query";

import { checkTryOnAvailability, createTryOn } from "../api/tryOnApi";

export const useTryOnAvailability = (
	productId: number | string,
	selectedColor: string,
) => {
	return useQuery({
		queryKey: ["try-on-availability", productId, selectedColor],
		queryFn: () => checkTryOnAvailability(productId, selectedColor),
		staleTime: 0,
		retry: false,
	});
};

export const useTryOn = () => {
	return useMutation({
		mutationFn: createTryOn,
		retry: false,
		gcTime: 0,
	});
};
