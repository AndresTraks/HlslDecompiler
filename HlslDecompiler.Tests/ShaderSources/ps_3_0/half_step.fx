sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half4 t0 = tex2D(s0, texcoord);
	return half4(step(t0.x, 0.5), t0.yzw);
}
