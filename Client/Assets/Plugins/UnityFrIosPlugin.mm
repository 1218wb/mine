//
//  UnityFrIosPlugin.m
//  Unity-iPhone
//
//  Created by White-mac on 2016. 6. 27..
//
//
#import "UnityFrIosPlugin.h"
#import <CoreTelephony/CTCarrier.h>
#import <CoreTelephony/CTTelephonyNetworkInfo.h>
#import <Foundation/Foundation.h>

@implementation UnityFrIosPlugin

-(NSString*)getIsoCountryCode
{
    CTTelephonyNetworkInfo *network_Info = [CTTelephonyNetworkInfo new];
    CTCarrier *carrier = network_Info.subscriberCellularProvider;
    
    NSLog(@"country code is: %@", carrier.mobileCountryCode);
    NSLog(@"ISO country code is: %@", carrier.isoCountryCode);
    
    return carrier.isoCountryCode;
}

@end

char* cStringCopy(const char* string)
{
    if(string == NULL)
        return NULL;
    
    char* res = (char*)malloc(strlen(string) + 1);
    strcpy(res, string);
    
    return res;
}

extern "C"
{
    char* getIsoCountryCode()
    {
        CTTelephonyNetworkInfo *network_Info = [CTTelephonyNetworkInfo new];
        CTCarrier *carrier = network_Info.subscriberCellularProvider;
        
        NSLog(@"country code is: %@", carrier.mobileCountryCode);
        NSLog(@"ISO country code is: %@", carrier.isoCountryCode);
        
        return cStringCopy([carrier.isoCountryCode UTF8String]);
    }
}