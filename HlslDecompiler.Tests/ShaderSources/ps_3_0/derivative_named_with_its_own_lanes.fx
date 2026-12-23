sampler2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float2 t0 = ddy(i.texcoord1);
	float2 t1 = ddx(i.texcoord1);
	float4 t2 = tex2Dgrad(t, i.texcoord, 2 * t1, 2 * t0);
	return tex2Dgrad(t, 2 * i.texcoord, t1, t0) + t2;
}
