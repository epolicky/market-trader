// Create a React component that will retrieve elastic search data from an index called marketstats_2022_12_02 and display it in a table
 
 import React, { useState, useEffect } from 'react';
 import { render } from 'react-dom';
 import { EuiBasicTable } from '@elastic/eui';
 import { EuiPage, EuiPageBody, EuiPageContent, EuiPageContentBody } from '@elastic/eui';
 
 const App = () => {
   const [data, setData] = useState([]);
 
   useEffect(() => {
     fetch('/api/marketstats_2022_12_02')
       .then((res) => res.json())
       .then((data) => setData(data));
   }, []);
 
   const columns = [
     {
       field: 'timestamp',
       name: 'Timestamp',
     },
     {
       field: 'open',
       name: 'Open',
     },
     {
       field: 'high',
       name: 'High',
     },
     {
       field: 'low',
       name: 'Low',
     },
     {
       field: 'close',
       name: 'Close',
     },
     {
       field: 'volume',
       name: 'Volume',
     },
   ];
 
   return (
     <EuiPage>
       <EuiPageBody>
         <EuiPageContent>
           <EuiPageContentBody>
             <EuiBasicTable items={data} columns={columns} />
           </EuiPageContentBody>
         </EuiPageContent>
       </EuiPageBody>
     </EuiPage>
   );
 };
 
 render(<App />, document.getElementById('root'));