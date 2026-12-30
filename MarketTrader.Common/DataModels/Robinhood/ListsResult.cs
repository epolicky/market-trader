// using System;
//
// namespace MarketTrader.Common.DataModels.Robinhood
// {
//
//     public class ListsResult
//     {
//         public string next { get; set; }
//         public object previous { get; set; }
//         public Result[] results { get; set; }
//     }
//
//     public class Result
//     {
//         public string child_sort_direction { get; set; }
//         public string child_sort_order { get; set; }
//         public DateTime created_at { get; set; }
//         public string display_description { get; set; }
//         public string display_name { get; set; }
//         public string id { get; set; }
//         public string owner_type { get; set; }
//         public Parent_Lists[] parent_lists { get; set; }
//         public string read_permission { get; set; }
//         public DateTime updated_at { get; set; }
//         public string background_color { get; set; }
//         public string foreground_color { get; set; }
//         public int item_count { get; set; }
//         public Child_Info child_info { get; set; }
//         public bool default_expanded { get; set; }
//         public Image_Urls image_urls { get; set; }
//         public Hero_Images hero_images { get; set; }
//         public string icon { get; set; }
//         public object[] related_lists { get; set; }
//         public bool followed { get; set; }
//         public Disclosure disclosure { get; set; }
//         public Collapsed_Disclosure collapsed_disclosure { get; set; }
//         public bool truncated { get; set; }
//     }
//
//     public class Child_Info
//     {
//         public string child_type { get; set; }
//         public object[] children { get; set; }
//     }
//
//     public class Image_Urls
//     {
//         public string circle_281 { get; set; }
//         public string circle_282 { get; set; }
//         public string circle_283 { get; set; }
//         public string circle_641 { get; set; }
//         public string circle_642 { get; set; }
//         public string circle_643 { get; set; }
//         public string header_mob1 { get; set; }
//         public string header_mob2 { get; set; }
//         public string header_mob3 { get; set; }
//         public string header_web1 { get; set; }
//         public string header_web2 { get; set; }
//         public string header_web3 { get; set; }
//         public string circle_2815 { get; set; }
//         public string circle_6415 { get; set; }
//         public string portrait_481 { get; set; }
//         public string portrait_482 { get; set; }
//         public string portrait_483 { get; set; }
//         public string header_mob15 { get; set; }
//         public string header_web15 { get; set; }
//         public string portrait_4815 { get; set; }
//     }
//
//     public class Hero_Images
//     {
//         public string header_mob1 { get; set; }
//         public string header_mob2 { get; set; }
//         public string header_mob3 { get; set; }
//         public string header_web1 { get; set; }
//         public string header_web2 { get; set; }
//         public string header_web3 { get; set; }
//         public string header_mob15 { get; set; }
//         public string header_web15 { get; set; }
//     }
//
//     public class Disclosure
//     {
//         public object[] attributes { get; set; }
//         public string text { get; set; }
//     }
//
//     public class Collapsed_Disclosure
//     {
//         public object[] attributes { get; set; }
//         public string text { get; set; }
//     }
//
//     public class Parent_Lists
//     {
//         public string background_color { get; set; }
//         public Child_Info1 child_info { get; set; }
//         public DateTime created_at { get; set; }
//         public bool default_expanded { get; set; }
//         public string display_description { get; set; }
//         public string display_name { get; set; }
//         public string foreground_color { get; set; }
//         public Image_Urls1 image_urls { get; set; }
//         public string icon { get; set; }
//         public int item_count { get; set; }
//         public string id { get; set; }
//         public string owner_type { get; set; }
//         public string read_permission { get; set; }
//         public DateTime updated_at { get; set; }
//         public Disclosure1 disclosure { get; set; }
//         public Collapsed_Disclosure1 collapsed_disclosure { get; set; }
//         public bool truncated { get; set; }
//     }
//
//     public class Child_Info1
//     {
//         public string child_type { get; set; }
//         public object[] children { get; set; }
//     }
//
//     public class Image_Urls1
//     {
//         public string circle_281 { get; set; }
//         public string circle_282 { get; set; }
//         public string circle_283 { get; set; }
//         public string circle_641 { get; set; }
//         public string circle_642 { get; set; }
//         public string circle_643 { get; set; }
//         public string header_mob1 { get; set; }
//         public string header_mob2 { get; set; }
//         public string header_mob3 { get; set; }
//         public string header_web1 { get; set; }
//         public string header_web2 { get; set; }
//         public string header_web3 { get; set; }
//         public string circle_2815 { get; set; }
//         public string circle_6415 { get; set; }
//         public string portrait_481 { get; set; }
//         public string portrait_482 { get; set; }
//         public string portrait_483 { get; set; }
//         public string header_mob15 { get; set; }
//         public string header_web15 { get; set; }
//         public string portrait_4815 { get; set; }
//     }
//
//     public class Disclosure1
//     {
//         public object[] attributes { get; set; }
//         public string text { get; set; }
//     }
//
//     public class Collapsed_Disclosure1
//     {
//         public object[] attributes { get; set; }
//         public string text { get; set; }
//     }
// }