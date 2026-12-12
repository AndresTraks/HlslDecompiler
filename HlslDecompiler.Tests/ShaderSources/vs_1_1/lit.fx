float4 v;
float4 ambient;

float4 main() : POSITION
{
	float2 t0 = lit(v.x, v.y, v.z).yz;
	return ambient * t0.x + t0.y;
}
