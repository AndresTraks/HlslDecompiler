cbuffer cb : register(b0)
{
	float4 offsets[6];
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.xy = texcoord.xy + offsets[0].xy;
	r0 = tex.Sample(s, r0.xy);
	r0 = min(r0, float4(1000000000, 1000000000, 1000000000, 1000000000));
	r1.xy = texcoord.xy + offsets[1].xy;
	r1 = tex.Sample(s, r1.xy);
	r0 = min(r0, r1);
	r1.xy = texcoord.xy + offsets[2].xy;
	r1 = tex.Sample(s, r1.xy);
	r0 = min(r0, r1);
	r1.xy = texcoord.xy + offsets[3].xy;
	r1 = tex.Sample(s, r1.xy);
	r0 = min(r0, r1);
	r1.xy = texcoord.xy + offsets[4].xy;
	r1 = tex.Sample(s, r1.xy);
	r0 = min(r0, r1);
	r1.xy = texcoord.xy + offsets[5].xy;
	r1 = tex.Sample(s, r1.xy);
	o = min(r0, r1);

	return o;
}
