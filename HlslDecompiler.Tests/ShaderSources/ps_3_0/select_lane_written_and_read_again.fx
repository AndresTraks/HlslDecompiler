float4 params;
sampler2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = tex2D(t, i.texcoord);
	float4 t1 = params.x >= t0.w ? i.color : t0 * i.color;
	return float4(t1.w >= params.y ? t1.xyz : 0.5 * t1.xyz, t1.w);
}
