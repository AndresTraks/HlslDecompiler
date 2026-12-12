float4 tint;
float time;

half4 main(half3 texcoord : TEXCOORD) : COLOR
{
	half3 t0 = sin(4 * texcoord + time);
	return (half4)float4(t0 * tint.xyz, tan(texcoord.z));
}
