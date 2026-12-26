float tol;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = length(texcoord.xyz) - tol;
	float t1 = t0 >= 0 ? texcoord.w : 0;
	clip(t0);
	return float4(texcoord.xyz, t1);
}
