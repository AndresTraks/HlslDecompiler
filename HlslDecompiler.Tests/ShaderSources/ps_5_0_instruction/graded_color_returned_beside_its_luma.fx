cbuffer C : register(b0)
{
	float exposure;
	float whitePoint;
	float3 lift;
	float3 gamma;
	float3 gain;
};

SamplerState s;
Texture2D hdr;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	float3 r2;
	r0.xyz = hdr.Sample(s, texcoord.xy).xyz;
	r0.xyz = r0.xyz * exposure;
	r1 = r0.xyz * float3(2.50999999, 2.50999999, 2.50999999) + float3(0.0299999993, 0.0299999993, 0.0299999993);
	r1 = r0.xyz * r1.xyz;
	r2 = r0.xyz * float3(2.43000007, 2.43000007, 2.43000007) + float3(0.589999974, 0.589999974, 0.589999974);
	r0.xyz = r0.xyz * r2.xyz + float3(0.140000001, 0.140000001, 0.140000001);
	r0.xyz = saturate(r1.xyz / r0.xyz);
	r1.xy = whitePoint * float2(2.50999999, 2.43000007) + float2(0.0299999993, 0.589999974);
	r0.w = r1.x * whitePoint;
	r1.x = whitePoint * r1.y + 0.140000001;
	r0.w = saturate(r0.w / r1.x);
	r0.xyz = r0.xyz / r0.www;
	r1 = -(r0.xyz) + float3(1, 1, 1);
	r1 = r1.xyz * lift.xyz;
	r0.xyz = r0.xyz * gain.xyz + r1.xyz;
	r0.xyz = max(r0.xyz, float3(0, 0, 0));
	r0.xyz = log2(r0.xyz);
	r1 = float3(1, 1, 1) / gamma.xyz;
	r0.xyz = r0.xyz * r1.xyz;
	r0.xyz = exp2(r0.xyz);
	o.w = dot(r0.xyz, float3(0.212599993, 0.715200007, 0.0722000003));
	o.xyz = r0.xyz;

	return o;
}
