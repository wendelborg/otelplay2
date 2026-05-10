import { useGetWeatherForecast } from '../api/generated/endpoints'
import { getWeatherForecastResponse } from '../api/generated/zod'

export function Forecast() {
  const { data, isLoading, error } = useGetWeatherForecast({
    query: {
      select: (response) => getWeatherForecastResponse.parse(response.data),
    },
  })

  if (isLoading) return <p>Loading…</p>
  if (error) return <p>Error: {String(error)}</p>
  if (!data) return null

  return (
    <ul>
      {data.map((f) => (
        <li key={f.date}>
          {f.date} — {f.temperatureC}°C ({f.summary ?? '—'})
        </li>
      ))}
    </ul>
  )
}
