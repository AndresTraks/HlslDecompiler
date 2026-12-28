cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0 = texel.xyxy * float4(1, 0, 2, 0) + texcoord.xyxy;
	r1 = tex.Sample(s, r0.xy);
	r0 = tex.Sample(s, r0.zw);
	r2 = -(texel.xyxy) * float4(1, 0, 2, 0) + texcoord.xyxy;
	r3 = tex.Sample(s, r2.xy);
	r2 = tex.Sample(s, r2.zw);
	r0 = r0 + r2;
	r1 = r1 + r3;
	r1 = r1 * float4(0.194594607, 0.194594607, 0.194594607, 0.194594607);
	r2 = tex.Sample(s, texcoord.xy);
	r1 = r2 * float4(0.227026999, 0.227026999, 0.227026999, 0.227026999) + r1;
	r0 = r0 * float4(0.121621601, 0.121621601, 0.121621601, 0.121621601) + r1;
	r1 = texel.xyxy * float4(3, 0, 4, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r3 = -(texel.xyxy) * float4(3, 0, 4, 0) + texcoord.xyxy;
	r4 = tex.Sample(s, r3.xy);
	r3 = tex.Sample(s, r3.zw);
	r1 = r1 + r3;
	r2 = r2 + r4;
	r0 = r2 * float4(0.0540539995, 0.0540539995, 0.0540539995, 0.0540539995) + r0;
	o = r1 * float4(0.0162160005, 0.0162160005, 0.0162160005, 0.0162160005) + r0;

	return o;
}
