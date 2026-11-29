float i;

struct PS_IN
{
	float4 a : A;
	float4 b : B;
};

float4 main(PS_IN i_) : SV_Target
{
	return i_.a * i + i_.b;
}
