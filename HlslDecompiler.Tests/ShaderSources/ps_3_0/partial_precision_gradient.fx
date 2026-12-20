float4 k;
sampler2D s0;
sampler2D s1;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half2 t0 = tex2D(s0, texcoord).xy;
	return tex2Dgrad(s1, t0, ddx(texcoord), ddy(texcoord)) * k;
}
