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
    <table>
      <thead>
        <tr>
          <th>Date</th>
          <th>Temp (°C)</th>
          <th>Temp (°F)</th>
          <th>Summary</th>
        </tr>
      </thead>
      <tbody>
        {data.map((f) => (
          <tr key={f.date}>
            <td>{f.date}</td>
            <td>{f.temperatureC}</td>
            <td>{f.temperatureF}</td>
            <td>{f.summary ?? '—'}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
