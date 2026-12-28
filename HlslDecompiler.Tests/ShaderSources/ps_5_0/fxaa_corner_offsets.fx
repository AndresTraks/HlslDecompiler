cbuffer P : register(b0)
{
	float2 rcpFrame;
};

SamplerState s;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = src.Sample(s, i.texcoord).xyz;
	float t1 = dot(t0, float3(0.298999995, 0.587000012, 0.114000000));
	float3 t2 = src.Sample(s, i.texcoord + rcpFrame).xyz;
	float t3 = dot(t2, float3(0.298999995, 0.587000012, 0.114000000));
	float3 t4 = src.Sample(s, i.texcoord - rcpFrame).xyz;
	float t5 = dot(t4, float3(0.298999995, 0.587000012, 0.114000000));
	float4 t6 = i.texcoord.xyxy + float4(1, -1, -1, 1) * rcpFrame.xyxy;
	float3 t7 = src.Sample(s, t6.xy).xyz;
	float t8 = dot(t7, float3(0.298999995, 0.587000012, 0.114000000));
	float3 t9 = src.Sample(s, t6.zw).xyz;
	float t10 = dot(t9, float3(0.298999995, 0.587000012, 0.114000000));
	float t11 = max(t1, max(max(t3, t10), max(t5, t8)));
	float t12 = min(t1, min(min(t3, t10), min(t5, t8)));
	if (t11 - t12 < max(0.125 * t11, 0.0311999992)) return float4(t0, 1);
	float t13 = 1 / (max(0.03125 * (t5 + t8 + t10 + t3), 0.0078125) + min(abs(t5 + t8 - (t3 + t10)), abs(t5 + t10 - (t3 + t8))));
	float2 t14 = clamp(t13 * float2(-(t5 + t8 - (t3 + t10)), t5 + t10 - (t3 + t8)), -8, 8) * rcpFrame;
	float4 t15 = float4(-0.166666672, -0.166666672, 0.166666672, 0.166666672) * t14.xyxy + i.texcoord.xyxy;
	float3 t16 = src.Sample(s, t15.xy).xyz + src.Sample(s, t15.zw).xyz;
	float3 t17 = float3(0.5, 0.5, -0.5) * t14.xyx + i.texcoord.xyx;
	float t18 = -0.5 * t14.y + i.texcoord.y;
	float3 t19 = src.Sample(s, float2(t17.z, t18)).xyz;
	float3 t20 = 0.25 * t16 + 0.25 * (src.Sample(s, t17.xy).xyz + t19);
	float t21 = dot(t20, float3(0.298999995, 0.587000012, 0.114000000));
	bool t22 = t11 < t21 || t21 < t12;
	return float4(t22 ? 0.5 * t16 : t20, 1);
}
