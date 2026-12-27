import { createContext, useContext } from "react";
import type { ShopOwnerResponse } from "../shops/api/shopApi";

interface SellerShopContextValue {
	shopId: string | null;
	selectedShop: ShopOwnerResponse | undefined;
	shops: ShopOwnerResponse[];
	isLoading: boolean;
}

export const SellerShopContext = createContext<SellerShopContextValue | null>(
	null,
);

export const useSellerShop = () => {
	const context = useContext(SellerShopContext);

	if (!context) {
		throw new Error("useSellerShop must be used within SellerLayout");
	}

	return context;
};
