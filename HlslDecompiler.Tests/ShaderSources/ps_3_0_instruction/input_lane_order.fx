float4 tint;
sampler2D s0;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
	float4 texcoord2 : TEXCOORD2;
	float4 texcoord3 : TEXCOORD3;
};

struct PS_OUT
{
	float4 color : COLOR;
	float4 color1 : COLOR1;
};

PS_OUT main(PS_IN i)
{
	PS_OUT o;

	float4 r0;
	float4 r1;
	r0 = tex2D(s0, i.texcoord1.xy);
	r1 = i.texcoord;
	o.color = r0 * r1 + i.texcoord3;
	o.color1 = tint * i.texcoord2.w;

	return o;
}
