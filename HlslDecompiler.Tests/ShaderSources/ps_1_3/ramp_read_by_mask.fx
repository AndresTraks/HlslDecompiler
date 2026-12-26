float4 c0;
sampler2D s0;
sampler2D s1;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float2 t0 = tex2D(s0, i.texcoord).xw;
	float4 t1 = tex2D(s1, t0.yx);
	float4 t2 = t1 * i.color;
	return float4(0.5 * (t2.xyz + c0.xyz), t2.w);
}
