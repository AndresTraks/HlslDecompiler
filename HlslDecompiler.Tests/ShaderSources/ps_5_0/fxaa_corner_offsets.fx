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
	float3 t6 = src.Sample(s, i.texcoord.xy + float2(-1, 1) * rcpFrame.xy).xyz;
	float t7 = dot(t6, float3(0.298999995, 0.587000012, 0.114000000));
	float3 t8 = src.Sample(s, i.texcoord.xy + float2(1, -1) * rcpFrame.xy).xyz;
	float t9 = dot(t8, float3(0.298999995, 0.587000012, 0.114000000));
	float t10 = max(t1, max(max(t3, t7), max(t5, t9)));
	float t11 = min(t1, min(min(t3, t7), min(t5, t9)));
	if (t10 - t11 < max(0.125 * t10, 0.0311999992)) return float4(t0, 1);
	float t12 = 1 / (max(0.03125 * (t5 + t9 + t7 + t3), 0.0078125) + min(abs(t5 + t7 - (t3 + t9)), abs(t5 + t9 - (t3 + t7))));
	float2 t13 = clamp(t12 * float2(-(t5 + t9 - (t3 + t7)), t5 + t7 - (t3 + t9)), -8, 8) * rcpFrame;
	float4 t14 = float4(-0.166666672, -0.166666672, 0.166666672, 0.166666672) * t13.xyxy + i.texcoord.xyxy;
	float3 t15 = src.Sample(s, t14.xy).xyz + src.Sample(s, t14.zw).xyz;
	float3 t16 = float3(0.5, 0.5, -0.5) * t13.xyx + i.texcoord.xyx;
	float t17 = -0.5 * t13.y + i.texcoord.y;
	float3 t18 = src.Sample(s, float2(t16.z, t17)).xyz;
	float3 t19 = 0.25 * t15 + 0.25 * (src.Sample(s, t16.xy).xyz + t18);
	float t20 = dot(t19, float3(0.298999995, 0.587000012, 0.114000000));
	bool t21 = t10 < t20 || t20 < t11;
	return float4(t21 ? 0.5 * t15 : t19, 1);
}
