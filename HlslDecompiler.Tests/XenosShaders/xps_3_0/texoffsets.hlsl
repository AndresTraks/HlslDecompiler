sampler2D s0;
sampler2D s1;
sampler1D s2;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = float4(i.texcoord.yxx + 1.5, -0.5);
	float2 t1 = i.texcoord + float2(0.5, -0.5);
	float4 t2 = tex1D(s2, i.texcoord1 + 0.5);
	float4 t3 = tex2Dbias(s1, float4(i.texcoord.xyy, 0.5));
	float4 t4 = tex2D(s0, t1) + tex2D(s0, t1.yx);
	float4 t5 = tex2Dbias(s1, t0);
	return float4(t2.x + t5.x + t3.x * t4.x, t3.yzw * t4.yzw + t5.yzw + t2.yzw);
}
