sap.ui.define([
    "sap/ui/core/mvc/Controller",
    "sap/ui/model/json/JSONModel"
], function (Controller, JSONModel) {
    "use strict";

    return Controller.extend("ui5orderapp.controller.MainView", {

        onInit: function () {
            this._oModel = new JSONModel({ nodes: [] });
            this.getView().setModel(this._oModel);

            this._endCursor = null;      
            this._hasNextPage = true;    
            this._isFetching = false;    

            this._loadData();
        },

        // Search is temporarily just a "refresh" button since we removed filters
        onSearch: function () {
            this._endCursor = null;
            this._hasNextPage = true;
            this._oModel.setProperty("/nodes", []);
            this._loadData();
        },

        onUpdateStarted: function (oEvent) {
            var sReason = oEvent.getParameter("reason");
            if (sReason === "Growing" && !this._isFetching && this._hasNextPage) {
                this._loadData();
            }
        },

        _loadData: async function () {
            this._isFetching = true; 

            // 1. A perfectly clean query: ONLY pagination fields, no where clauses.
            const query = `
                query GetOrdersList($first: Int!, $after: String) {
                  orders(first: $first, after: $after) {
                    pageInfo {
                      hasNextPage
                      endCursor
                    }
                    nodes {
                      orderId
                      material
                      scheduledBasicStartTime
                    }
                  }
                }
            `;

            // 2. Only pass the variables the query actually asks for
            const variables = {
                first: 50,
                after: this._endCursor
            };

            try {
                const response = await fetch("http://localhost:8081/graphql", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ query, variables })
                });

                // 3. Pro-Tip: Catch 400 errors and read the GraphQL complaint
                if (!response.ok) {
                    const errorDetails = await response.text();
                    console.error("GraphQL 400 Error Details:", errorDetails);
                    return; 
                }

                const result = await response.json();
                
                // 4. Update the pagination bookmarks and append data
                if (result.data && result.data.orders) {
                    const connection = result.data.orders;
                    this._hasNextPage = connection.pageInfo.hasNextPage;
                    this._endCursor = connection.pageInfo.endCursor;
                    this._appendData(connection.nodes);
                }
            } catch (error) {
                console.error("Network or parsing failed:", error);
            } finally {
                this._isFetching = false; 
            }
        },

        _appendData: function (newNodes) {
            var aCurrentNodes = this._oModel.getProperty("/nodes");
            var aCombinedNodes = aCurrentNodes.concat(newNodes);
            this._oModel.setProperty("/nodes", aCombinedNodes);
        }
    });
});