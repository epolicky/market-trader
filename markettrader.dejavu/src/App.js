
import React from 'react';
import ReactDOM from 'react-dom';

import {
	ReactiveBase,
	DataSearch,
	MultiList,
	SelectedFilters,
	ReactiveList
} from '@appbaseio/reactivesearch';
import {
	Row,
	Button,
	Col,
	Card,
	Switch,
	Tree,
	Popover,
	Affix
} from 'antd';
//import 'antd/dist/antd.css';


import createDOMPurify from 'dompurify';

const DOMPurify = createDOMPurify(window);

function getNestedValue(obj, path) {
	const keys = path.split('.');
	const currentObject = obj;
	const nestedValue = keys.reduce((value, key) => {
		if (value) {
			return value[key];
		}
		return '';
	}, currentObject);
	if (typeof nestedValue === 'object') {
		return JSON.stringify(nestedValue);
	}
	return nestedValue;
}

function renderItem(res, triggerClickAnalytics) {
	let { image, url, description, title } = { "title": "asksize", "description": "average_volume", "image": "avgvolvel", "url": "cumpriceacceleration", "showRest": true };
	image = getNestedValue(res, image);
	title = getNestedValue(res, title);
	url = getNestedValue(res, url);
	description = getNestedValue(res, description)
	return (
		<Row onClick={triggerClickAnalytics} type="flex" gutter={16} key={res._id} style={{ margin: '20px auto', borderBottom: '1px solid #ededed' }}>
			<Col span={image ? 6 : 0}>
				{image && <img src={image} alt={title} />}
			</Col>
			<Col span={image ? 18 : 24}>
				<h3 style={{ fontWeight: '600' }} dangerouslySetInnerHTML={{ __html: DOMPurify.sanitize(title || 'Choose a valid Title Field') }} />
				<p style={{ fontSize: '1em' }} dangerouslySetInnerHTML={{ __html: DOMPurify.sanitize(description || 'Choose a valid Description Field') }} />
			</Col>
			<div style={{ padding: '20px' }}>
				{url ? <Button shape="circle" icon="link" style={{ marginRight: '5px' }} onClick={() => window.open(url, '_blank')} />
					: null}
			</div>
		</Row>
	);
};

const App = () => (
	<ReactiveBase
		app="marketstats_2022_12_02"
		credentials={process.env.REACT_APP_ES_CREDENTIALS}
		url="https://localhost:9200"
		analytics={true}
		searchStateHeader
	>
		<Row gutter={16} style={{ padding: 20 }}>
			<Col span={12}>
				<Card>
					<MultiList
						componentId="list-1"
						dataField="avgpricevel"
						size={100}
						style={{
							marginBottom: 20
						}}
					/>
				</Card>
			</Col>
			<Col span={12}>
				<DataSearch
					componentId="search"
					dataField={[
						'symbol'
					]}
					fieldWeights={[
						1
					]}
					fuzziness={0}
					highlightField={[
						'symbol'
					]}
					style={{
						marginBottom: 20
					}}
				/>

				<SelectedFilters />
				<div id="result">
					<ReactiveList
						componentId="result"
						dataField="_score"
						pagination={true}
						react={{
							and: [
								'search',
								'list-1'
							]
						}}
						renderItem={renderItem}
						size={5}
						style={{
							marginTop: 20
						}}
					/>
				</div>
			</Col>

		</Row>
	</ReactiveBase>
);

export default App;