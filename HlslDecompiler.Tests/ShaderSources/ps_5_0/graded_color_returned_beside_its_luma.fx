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
	float t0 = saturate((2.50999999 * whitePoint + 0.0299999993) * whitePoint / ((2.43000007 * whitePoint + 0.589999974) * whitePoint + 0.140000001));
	float3 t1 = hdr.Sample(s, texcoord).xyz * exposure;
	float3 t2 = saturate(t1 * (2.50999999 * t1 + 0.0299999993) / (t1 * (2.43000007 * t1 + 0.589999974) + 0.140000001)) / t0;
	float3 t3 = max((1 - t2) * lift + t2 * gain, 0);
	float3 t4 = pow(t3, 1 / gamma);
	return float4(t4, dot(t4, float3(0.212599993, 0.715200007, 0.0722000003)));
}
