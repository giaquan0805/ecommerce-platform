import { useQuery } from "@tanstack/react-query";
import { getCart } from "../api/cartApi";
import { useAuth } from "../../auth/context/AuthContext";

export const useCart = () => {
	const { user, isAuthenticated } = useAuth();

	return useQuery({
		queryKey: ["cart", user?.userId],
		queryFn: getCart,
		enabled: isAuthenticated,
	});
};
