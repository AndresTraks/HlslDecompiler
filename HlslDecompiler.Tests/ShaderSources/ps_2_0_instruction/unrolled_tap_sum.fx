float4 offsets[6] : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	float4 r5;
	r0.xy = texcoord.xy + offsets[1].xy;
	r1.xy = texcoord.xy + offsets[0].xy;
	r2.xy = texcoord.xy + offsets[2].xy;
	r3.xy = texcoord.xy + offsets[3].xy;
	r4.xy = texcoord.xy + offsets[4].xy;
	r5.xy = texcoord.xy + offsets[5].xy;
	r0 = tex2D(tex, r0.xy);
	r1 = tex2D(tex, r1.xy);
	r2 = tex2D(tex, r2.xy);
	r3 = tex2D(tex, r3.xy);
	r4 = tex2D(tex, r4.xy);
	r5 = tex2D(tex, r5.xy);
	r0 = r0 * offsets[1].w;
	r0 = r1 * offsets[0].w + r0;
	r0 = r2 * offsets[2].w + r0;
	r0 = r3 * offsets[3].w + r0;
	r0 = r4 * offsets[4].w + r0;
	r0 = r5 * offsets[5].w + r0;
	o = r0;

	return o;
}
